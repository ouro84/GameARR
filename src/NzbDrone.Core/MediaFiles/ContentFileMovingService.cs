using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMoveContentFiles
    {
        ContentFile MoveContentFile(ContentFile contentFile, Game game);
        ContentFile MoveContentFile(ContentFile contentFile, LocalContent localContent, IElementReplacement replacement = null);
        ContentFile CopyContentFile(ContentFile contentFile, LocalContent localContent, IElementReplacement replacement = null);
    }

    public class ContentFileMovingService : IMoveContentFiles
    {
        private readonly IContentService _contentService;
        private readonly IUpdateContentFileService _updateContentFileService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IDiskElementTransferService _transferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IImportScript _scriptImportDecider;
        private readonly IRootFolderService _rootFolderService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IConfigService _configService;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public ContentFileMovingService(IContentService contentService,
                                IUpdateContentFileService updateContentFileService,
                                IBuildFileNames buildFileNames,
                                IDiskElementTransferService transferService,
                                IDiskProvider diskProvider,
                                IMediaFileAttributeService mediaFileAttributeService,
                                IImportScript scriptImportDecider,
                                IRootFolderService rootFolderService,
                                IEventAggregator eventAggregator,
                                IConfigService configService,
                                IPlatformPathService platformPathService,
                                Logger logger)
        {
            _contentService = contentService;
            _updateContentFileService = updateContentFileService;
            _buildFileNames = buildFileNames;
            _transferService = transferService;
            _diskProvider = diskProvider;
            _mediaFileAttributeService = mediaFileAttributeService;
            _scriptImportDecider = scriptImportDecider;
            _rootFolderService = rootFolderService;
            _eventAggregator = eventAggregator;
            _configService = configService;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public ContentFile MoveContentFile(ContentFile contentFile, Game game)
        {
            var contents = _contentService.GetContentsByFileId(contentFile.Id);
            return MoveContentFile(contentFile, game, contents);
        }

        private ContentFile MoveContentFile(ContentFile contentFile, Game game, List<Content> contents)
        {
            var filePath = _buildFileNames.BuildFilePath(contents.First(), game, contentFile, contentFile.GetExtension());

            EnsureContentFolder(contentFile, game, contents.Select(v => v.PlatformId).First(), filePath);

            _logger.Debug("Renaming content file: {0} to {1}", contentFile, filePath);

            return TransferFile(contentFile, game, contents, filePath, TransferMode.Move);
        }

        public ContentFile MoveContentFile(ContentFile contentFile, LocalContent localContent, IElementReplacement replacement = null)
        {
            var filePath = _buildFileNames.BuildFilePath(localContent.Contents.First(), localContent.Game, contentFile, contentFile.GetExtension(), null, localContent.CustomFormats);

            EnsureContentFolder(contentFile, localContent, filePath);

            _logger.Debug("Moving content file: {0} to {1}", contentFile.Path, filePath);

            return TransferFile(contentFile, localContent.Game, localContent.Contents, filePath, TransferMode.Move, localContent, replacement);
        }

        public ContentFile CopyContentFile(ContentFile contentFile, LocalContent localContent, IElementReplacement replacement = null)
        {
            var filePath = _buildFileNames.BuildFilePath(localContent.Contents.First(), localContent.Game, contentFile, contentFile.GetExtension(), null, localContent.CustomFormats);

            EnsureContentFolder(contentFile, localContent, filePath);

            if (_configService.CopyUsingHardlinks)
            {
                _logger.Debug("Attempting to hardlink content file: {0} to {1}", contentFile.Path, filePath);
                return TransferFile(contentFile, localContent.Game, localContent.Contents, filePath, TransferMode.HardLinkOrCopy, localContent, replacement);
            }

            _logger.Debug("Copying content file: {0} to {1}", contentFile.Path, filePath);
            return TransferFile(contentFile, localContent.Game, localContent.Contents, filePath, TransferMode.Copy, localContent, replacement);
        }

        private ContentFile TransferFile(ContentFile contentFile, Game game, List<Content> contents, string destinationFilePath, TransferMode mode, LocalContent localContent = null, IElementReplacement replacement = null)
        {
            Ensure.That(contentFile, () => contentFile).IsNotNull();
            Ensure.That(game, () => game).IsNotNull();
            Ensure.That(destinationFilePath, () => destinationFilePath).IsValidPath(PathValidationType.CurrentOs);

            var contentFilePath = contentFile.Path ?? _platformPathService.GetPath(game, contentFile);

            if (!_diskProvider.ElementExists(contentFilePath))
            {
                throw new FileNotFoundException("Content file path does not exist", contentFilePath);
            }

            if (contentFilePath == destinationFilePath)
            {
                throw new SameFilenameException("File not moved, source and destination are the same", contentFilePath);
            }

            contentFile.RelativePath = game.Path.GetRelativePath(destinationFilePath);

            if (localContent is not null)
            {
                localContent.FileNameBeforeRename = contentFile.RelativePath;

                // The script is told where the previous game went, and may write to the same path
                if (_configService.UseScriptImport)
                {
                    replacement?.Remove();
                }
            }

            if (localContent is not null && _scriptImportDecider.TryImport(contentFilePath, destinationFilePath, localContent, contentFile, mode) is var scriptImportDecision && scriptImportDecision != ScriptImportDecision.DeferMove)
            {
                if (scriptImportDecision == ScriptImportDecision.RenameRequested)
                {
                    try
                    {
                        MoveContentFile(contentFile, game, contentFile.Contents);
                    }
                    catch (SameFilenameException)
                    {
                        _logger.Debug("No rename was required. File already exists at destination.");
                    }
                }

                replacement?.Confirm();
            }
            else
            {
                _transferService.Transfer(contentFilePath, destinationFilePath, mode, replacement);
            }

            // The game is in place: from here on, nothing may fail the import
            try
            {
                _updateContentFileService.ChangeFileDateForFile(contentFile, game, contents);
                _mediaFileAttributeService.SetFolderLastWriteTime(game.Path, contentFile.DateAdded);

                if (game.SeasonFolder)
                {
                    var portFolder = Path.GetDirectoryName(destinationFilePath);

                    _mediaFileAttributeService.SetFolderLastWriteTime(portFolder, contentFile.DateAdded);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set last write time");
            }

            try
            {
                if (contentFile.IsFolder)
                {
                    _mediaFileAttributeService.SetGameFolderPermissions(destinationFilePath);
                }
                else
                {
                    _mediaFileAttributeService.SetFilePermissions(destinationFilePath);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set permissions");
            }

            return contentFile;
        }

        private void EnsureContentFolder(ContentFile contentFile, LocalContent localContent, string filePath)
        {
            EnsureContentFolder(contentFile, localContent.Game, localContent.PlatformId, filePath);
        }

        private void EnsureContentFolder(ContentFile contentFile, Game game, int platformId, string filePath)
        {
            var contentFolder = Path.GetDirectoryName(filePath);
            var portFolder = _buildFileNames.BuildPortPath(game, platformId);
            var gameFolder = game.Path;
            var rootFolder = _rootFolderService.GetBestRootFolderPath(gameFolder);

            if (rootFolder.IsNullOrWhiteSpace())
            {
                throw new RootFolderNotFoundException($"Root folder was not found, '{gameFolder}' is not a subdirectory of a defined root folder.");
            }

            if (!_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            var changed = false;
            var newEvent = new ContentFolderCreatedEvent(game, contentFile);

            if (!_diskProvider.FolderExists(gameFolder))
            {
                CreateFolder(gameFolder);
                newEvent.GameFolder = gameFolder;
                changed = true;
            }

            if (gameFolder != portFolder && !_diskProvider.FolderExists(portFolder))
            {
                CreateFolder(portFolder);
                newEvent.PortFolder = portFolder;
                changed = true;
            }

            if (portFolder != contentFolder && !_diskProvider.FolderExists(contentFolder))
            {
                CreateFolder(contentFolder);
                newEvent.ContentFolder = contentFolder;
                changed = true;
            }

            if (changed)
            {
                _eventAggregator.PublishEvent(newEvent);
            }
        }

        private void CreateFolder(string directoryName)
        {
            Ensure.That(directoryName, () => directoryName).IsNotNullOrWhiteSpace();

            var parentFolder = new OsPath(directoryName).Directory.FullPath;
            if (!_diskProvider.FolderExists(parentFolder))
            {
                CreateFolder(parentFolder);
            }

            try
            {
                _diskProvider.CreateFolder(directoryName);
            }
            catch (IOException ex)
            {
                _logger.Error(ex, "Unable to create directory: {0}", directoryName);
            }

            _mediaFileAttributeService.SetFolderPermissions(directoryName);
        }
    }
}
