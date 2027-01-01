using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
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
        private readonly ILibraryElementService _libraryElementService;
        private readonly IElementLayoutService _elementLayoutService;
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
                                ILibraryElementService libraryElementService,
                                IElementLayoutService elementLayoutService,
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
            _libraryElementService = libraryElementService;
            _elementLayoutService = elementLayoutService;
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
            var layout = _elementLayoutService.Read(contentFile, GetPath(contentFile));
            var filePath = _buildFileNames.BuildFilePath(contents.First(), game, contentFile, layout.Extension);

            _logger.Debug("Renaming content file: {0} to {1}", contentFile, filePath);

            return TransferFile(contentFile, game, contents, filePath, layout, TransferMode.Move);
        }

        public ContentFile MoveContentFile(ContentFile contentFile, LocalContent localContent, IElementReplacement replacement = null)
        {
            var layout = _elementLayoutService.Read(contentFile, contentFile.Path);
            var filePath = _buildFileNames.BuildFilePath(localContent.Contents.First(), localContent.Game, contentFile, layout.Extension, null, localContent.CustomFormats);

            _logger.Debug("Moving content file: {0} to {1}", contentFile.Path, filePath);

            return TransferFile(contentFile, localContent.Game, localContent.Contents, filePath, layout, TransferMode.Move, localContent, replacement);
        }

        public ContentFile CopyContentFile(ContentFile contentFile, LocalContent localContent, IElementReplacement replacement = null)
        {
            var layout = _elementLayoutService.Read(contentFile, contentFile.Path);
            var filePath = _buildFileNames.BuildFilePath(localContent.Contents.First(), localContent.Game, contentFile, layout.Extension, null, localContent.CustomFormats);

            if (_configService.CopyUsingHardlinks)
            {
                _logger.Debug("Attempting to hardlink content file: {0} to {1}", contentFile.Path, filePath);
                return TransferFile(contentFile, localContent.Game, localContent.Contents, filePath, layout, TransferMode.HardLinkOrCopy, localContent, replacement);
            }

            _logger.Debug("Copying content file: {0} to {1}", contentFile.Path, filePath);
            return TransferFile(contentFile, localContent.Game, localContent.Contents, filePath, layout, TransferMode.Copy, localContent, replacement);
        }

        private ContentFile TransferFile(ContentFile contentFile, Game game, List<Content> contents, string destinationFilePath, ElementLayout layout, TransferMode mode, LocalContent localContent = null, IElementReplacement replacement = null)
        {
            Ensure.That(contentFile, () => contentFile).IsNotNull();
            Ensure.That(game, () => game).IsNotNull();
            Ensure.That(destinationFilePath, () => destinationFilePath).IsValidPath(PathValidationType.CurrentOs);

            _platformPathService.EnsureUsable(contentFile.PlatformId);

            var contentFilePath = GetPath(contentFile);

            if (!_diskProvider.ElementExists(contentFilePath))
            {
                throw new FileNotFoundException("Content file path does not exist", contentFilePath);
            }

            // A script may have given its name to a folder and left its playlist to GameARR
            if (contentFilePath == destinationFilePath && layout.IsReady(Path.GetFileName(destinationFilePath)))
            {
                throw new SameFilenameException("File not moved, source and destination are the same", contentFilePath);
            }

            var name = _platformPathService.GetRelativePath(contentFile.PlatformId, destinationFilePath);

            // Before the previous game leaves and before a script writes anything
            _libraryElementService.EnsureFree(contentFile.PlatformId, name, contentFile.IsFolder, contents, contentFilePath);

            contentFile.RelativePath = name;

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
                _transferService.Transfer(contentFilePath, destinationFilePath, mode, replacement, layout);
            }

            // The game is in place: from here on, nothing may fail the import
            try
            {
                _updateContentFileService.ChangeFileDateForFile(contentFile, contents);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set last write time");
            }

            try
            {
                // A script may have chosen another name
                var elementPath = _platformPathService.GetPath(contentFile);

                if (contentFile.IsFolder)
                {
                    _mediaFileAttributeService.SetGameFolderPermissions(elementPath);
                }
                else
                {
                    _mediaFileAttributeService.SetFilePermissions(elementPath);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set permissions");
            }

            return contentFile;
        }

        private string GetPath(ContentFile contentFile)
        {
            return contentFile.Path ?? _platformPathService.GetPath(contentFile);
        }
    }
}
