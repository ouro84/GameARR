using System;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging;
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
                                            IHandleAsync<GameDeletedEvent>,
                                            IHandle<ContentFileDeletedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IGameService _gameService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IDiskElementService _diskElementService;
        private readonly IConfigService _configService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public MediaFileDeletionService(IDiskProvider diskProvider,
                                        IRecycleBinProvider recycleBinProvider,
                                        IMediaFileService mediaFileService,
                                        IGameService gameService,
                                        IRootFolderService rootFolderService,
                                        IDiskElementService diskElementService,
                                        IConfigService configService,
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
            _configService = configService;
            _commandResultReporter = commandResultReporter;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public void DeleteContentFile(Game game, ContentFile contentFile)
        {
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
                DeleteFromDisk(game, contentFile);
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
                        try
                        {
                            if (!DeleteFromDisk(game, contentFile))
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

        private bool DeleteFromDisk(Game game, ContentFile contentFile)
        {
            var path = _platformPathService.GetPath(game, contentFile);

            if (!_diskElementService.CanRemove(game, path))
            {
                throw new InvalidOperationException($"'{path}' is not inside the game folder, or holds another game: it is not deleted");
            }

            if (!_diskProvider.FolderExists(game.Path) || !_diskProvider.ElementExists(path, contentFile.IsFolder))
            {
                return false;
            }

            _logger.Info("Deleting content file: {0}", path);

            var subfolder = _diskProvider.GetParentFolder(game.Path).GetRelativePath(_diskProvider.GetParentFolder(path));

            _recycleBinProvider.Delete(path, subfolder);

            return true;
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            if (message.DeleteFiles)
            {
                var allGames = _gameService.GetAllGamePaths();
                var rootFolders = _rootFolderService.All();

                foreach (var game in message.Games)
                {
                    if (rootFolders.Any(r => game.Path.PathEquals(r.Path) || game.Path.IsParentPath(r.Path)))
                    {
                        _logger.Error("Game path: '{0}' holds a root folder, not deleting files.", game.Path);
                        return;
                    }

                    foreach (var s in allGames)
                    {
                        if (s.Key == game.Id)
                        {
                            continue;
                        }

                        if (game.Path.IsParentPath(s.Value))
                        {
                            _logger.Error("Game path: '{0}' is a parent of another game, not deleting files.", game.Path);
                            return;
                        }

                        if (game.Path.PathEquals(s.Value))
                        {
                            _logger.Error("Game path: '{0}' is the same as another game, not deleting files.", game.Path);
                            return;
                        }
                    }

                    if (_diskProvider.FolderExists(game.Path))
                    {
                        _recycleBinProvider.Delete(game.Path);
                    }
                }
            }
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(ContentFileDeletedEvent message)
        {
            if (!_configService.DeleteEmptyFolders || message.Reason == DeleteMediaFileReason.MissingFromDisk)
            {
                return;
            }

            var game = message.ContentFile.Game.Value;
            var gamePath = game.Path;

            _diskProvider.RemoveEmptyFolders(gamePath, _mediaFileService.GetFolderPaths(game));

            if (_diskProvider.FolderEmpty(gamePath))
            {
                _diskProvider.DeleteFolder(gamePath, false);
            }
        }
    }
}
