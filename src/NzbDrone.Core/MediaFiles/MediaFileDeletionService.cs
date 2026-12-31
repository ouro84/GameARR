using System;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDeleteMediaFiles
    {
        void DeleteContentFile(Game game, ContentFile contentFile);
    }

    public class MediaFileDeletionService : IDeleteMediaFiles,
                                            IExecute<DeleteGameFilesCommand>,
                                            IHandleAsync<GameDeletedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IGameService _gameService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IDiskElementService _diskElementService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public MediaFileDeletionService(IDiskProvider diskProvider,
                                        IRecycleBinProvider recycleBinProvider,
                                        IMediaFileService mediaFileService,
                                        IGameService gameService,
                                        IRootFolderService rootFolderService,
                                        IDiskElementService diskElementService,
                                        ICommandResultReporter commandResultReporter,
                                        IPlatformPathService platformPathService,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _gameService = gameService;
            _rootFolderService = rootFolderService;
            _diskElementService = diskElementService;
            _commandResultReporter = commandResultReporter;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public void DeleteContentFile(Game game, ContentFile contentFile)
        {
            contentFile.Game = game;

            var rootFolder = _rootFolderService.GetBestRootFolderPath(game.Path);

            if (!_diskProvider.FolderExists(rootFolder))
            {
                _logger.Warn("Game's root folder ({0}) doesn't exist.", rootFolder);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "Game's root folder ({0}) doesn't exist.", rootFolder);
            }

            if (_diskProvider.GetDirectories(rootFolder).Empty())
            {
                _logger.Warn("Game's root folder ({0}) is empty.", rootFolder);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "Game's root folder ({0}) is empty.", rootFolder);
            }

            try
            {
                DeleteFromDisk(contentFile);
            }
            catch (Exception e)
            {
                _logger.Error(e, "Unable to delete content file");
                throw new NzbDroneClientException(HttpStatusCode.InternalServerError, "Unable to delete content file");
            }

            // Delete the content file from the database to clean it up even if the file was already deleted
            _mediaFileService.Delete(contentFile, DeleteMediaFileReason.Manual);
        }

        public void Execute(DeleteGameFilesCommand message)
        {
            foreach (var gameId in message.GameIds)
            {
                try
                {
                    var game = _gameService.GetGame(gameId);
                    var mediaFiles = _mediaFileService.GetFilesByGame(gameId);

                    _logger.ProgressDebug("{0}: Deleting content files", game.Title);

                    if (mediaFiles.Count == 0)
                    {
                        _logger.Debug("No files found for game: {0}", game.Title);
                        continue;
                    }

                    var rootFolder = _rootFolderService.GetBestRootFolderPath(game.Path);

                    if (!_diskProvider.FolderExists(rootFolder))
                    {
                        _logger.Warn("Game's root folder ({0}) doesn't exist.", rootFolder);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    if (_diskProvider.GetDirectories(rootFolder).Empty())
                    {
                        _logger.Warn("Game's root folder ({0}) is empty.", rootFolder);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    if (!_diskProvider.FolderExists(game.Path))
                    {
                        _logger.Warn("Game's folder ({0}) does not exist.", game.Path);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    foreach (var contentFile in mediaFiles)
                    {
                        contentFile.Game = game;

                        try
                        {
                            if (!DeleteFromDisk(contentFile))
                            {
                                continue;
                            }
                        }
                        catch (Exception e)
                        {
                            _logger.Error(e, "Unable to delete content file");
                            _commandResultReporter.Report(CommandResult.Indeterminate);
                            continue;
                        }

                        _mediaFileService.Delete(contentFile, DeleteMediaFileReason.Manual);
                    }

                    _logger.ProgressDebug("{0}: Deleted content files", game.Title);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to delete files for game with ID: {0}", gameId);
                    _commandResultReporter.Report(CommandResult.Indeterminate);
                }
            }
        }

        // False when the element is no longer on disk
        private bool DeleteFromDisk(ContentFile contentFile, GameDeletedEvent deletion = null)
        {
            if (!_diskElementService.CanRemove(contentFile, out var refusal, deletion))
            {
                throw new InvalidOperationException($"'{contentFile.RelativePath}' is not deleted: {refusal}");
            }

            var game = contentFile.Game.Value;
            var path = _platformPathService.GetPath(game, contentFile);

            if (!_diskProvider.FolderExists(game.Path) || !_diskProvider.ElementExists(path, contentFile.IsFolder))
            {
                return false;
            }

            _logger.Info("Deleting content file: {0}", path);

            var subfolder = _diskProvider.GetParentFolder(game.Path).GetRelativePath(_diskProvider.GetParentFolder(path));

            _recycleBinProvider.Delete(path, subfolder);

            return true;
        }

        // Only what is linked to the games leaves the disk: their folders stay, with everything else in them
        public void HandleAsync(GameDeletedEvent message)
        {
            if (!message.DeleteFiles)
            {
                return;
            }

            foreach (var contentFile in message.ContentFiles)
            {
                var game = contentFile.Game.Value;

                try
                {
                    if (!DeleteFromDisk(contentFile, message))
                    {
                        _logger.Info("Nothing to delete for {0}, '{1}' is not in '{2}'", game.Title, contentFile.RelativePath, game.Path);
                    }
                }
                catch (Exception ex)
                {
                    var path = _platformPathService.TryGetPath(game, contentFile, out var fullPath) ? fullPath : contentFile.RelativePath;

                    _logger.Warn(ex, "'{0}' was not deleted with {1}: {2}", path, game.Title, ex.Message);
                }
            }
        }
    }
}
