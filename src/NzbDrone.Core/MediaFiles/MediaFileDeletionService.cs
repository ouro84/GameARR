using System;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDeleteMediaFiles
    {
        void DeleteContentFile(ContentFile contentFile);
    }

    public class MediaFileDeletionService : IDeleteMediaFiles,
                                            IExecute<DeleteGameFilesCommand>,
                                            IHandleAsync<GameDeletedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IGameService _gameService;
        private readonly IDiskElementService _diskElementService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public MediaFileDeletionService(IDiskProvider diskProvider,
                                        IRecycleBinProvider recycleBinProvider,
                                        IMediaFileService mediaFileService,
                                        IGameService gameService,
                                        IDiskElementService diskElementService,
                                        ICommandResultReporter commandResultReporter,
                                        IPlatformPathService platformPathService,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _gameService = gameService;
            _diskElementService = diskElementService;
            _commandResultReporter = commandResultReporter;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        // The message of each error is shown to the user
        public void DeleteContentFile(ContentFile contentFile)
        {
            try
            {
                DeleteFromDisk(contentFile);
            }
            catch (DeletionRefusedException e)
            {
                _logger.Warn(e.Message);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "{0}", e.Message);
            }
            catch (Exception e)
            {
                _logger.Error(e, "Unable to delete '{0}'", contentFile.RelativePath);
                throw new NzbDroneClientException(HttpStatusCode.InternalServerError, "'{0}' was not deleted: {1}", contentFile.RelativePath, e.Message);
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
                            _logger.Error(e, "Unable to delete '{0}' of {1}", contentFile.RelativePath, game.Title);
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
                throw new DeletionRefusedException($"'{contentFile.RelativePath}' is not deleted: {refusal}");
            }

            var path = _platformPathService.GetPath(contentFile);

            if (!_diskProvider.ElementExists(path, contentFile.IsFolder))
            {
                return false;
            }

            _logger.Info("Deleting content file: {0}", path);

            _recycleBinProvider.Delete(path);

            return true;
        }

        // Only what is linked to the games leaves the disk: the rest of the folder of their platform stays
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
                        _logger.Info("Nothing to delete for {0}, '{1}' is no longer in the folder of its platform", game.Title, contentFile.RelativePath);
                    }
                }
                catch (Exception ex)
                {
                    var path = _platformPathService.TryGetPath(contentFile, out var fullPath) ? fullPath : contentFile.RelativePath;

                    _logger.Warn(ex, "'{0}' was not deleted with {1}: {2}", path, game.Title, ex.Message);
                }
            }
        }
    }
}
