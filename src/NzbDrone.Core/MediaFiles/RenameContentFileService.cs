using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IRenameContentFileService
    {
        List<RenameContentFilePreview> GetRenamePreviews(int gameId);
        List<RenameContentFilePreview> GetRenamePreviews(int gameId, int platformId);
        List<RenameContentFilePreview> GetRenamePreviews(List<int> gameIds);
    }

    public class RenameContentFileService : IRenameContentFileService,
                                            IExecute<RenameFilesCommand>,
                                            IExecute<RenameGamesCommand>
    {
        private readonly IGameService _gameService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveContentFiles _contentFileMover;
        private readonly IEventAggregator _eventAggregator;
        private readonly IContentService _contentService;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IPlatformPathService _platformPathService;
        private readonly IElementLayoutService _elementLayoutService;
        private readonly Logger _logger;

        public RenameContentFileService(IGameService gameService,
                                        IMediaFileService mediaFileService,
                                        IMoveContentFiles contentFileMover,
                                        IEventAggregator eventAggregator,
                                        IContentService contentService,
                                        IBuildFileNames filenameBuilder,
                                        IPlatformPathService platformPathService,
                                        IElementLayoutService elementLayoutService,
                                        Logger logger)
        {
            _gameService = gameService;
            _mediaFileService = mediaFileService;
            _contentFileMover = contentFileMover;
            _eventAggregator = eventAggregator;
            _contentService = contentService;
            _filenameBuilder = filenameBuilder;
            _platformPathService = platformPathService;
            _elementLayoutService = elementLayoutService;
            _logger = logger;
        }

        public List<RenameContentFilePreview> GetRenamePreviews(int gameId)
        {
            var game = _gameService.GetGame(gameId);
            var contents = _contentService.GetContentByGame(gameId);
            var files = _mediaFileService.GetFilesByGame(gameId);

            return GetPreviews(game, contents, files)
                .OrderByDescending(e => e.PlatformId)
                .ThenByDescending(e => e.ContentNumbers.First())
                .ToList();
        }

        public List<RenameContentFilePreview> GetRenamePreviews(int gameId, int platformId)
        {
            var game = _gameService.GetGame(gameId);
            var contents = _contentService.GetContentsByPort(gameId, platformId);
            var files = _mediaFileService.GetFilesByPort(gameId, platformId);

            return GetPreviews(game, contents, files)
                .OrderByDescending(e => e.ContentNumbers.First()).ToList();
        }

        public List<RenameContentFilePreview> GetRenamePreviews(List<int> gameIds)
        {
            var gameList = _gameService.GetGames(gameIds);
            var contentsList = _contentService.GetContentsByGames(gameIds).ToLookup(e => e.GameId);
            var filesList = _mediaFileService.GetFilesByGameIds(gameIds).ToLookup(f => f.GameId);

            return gameList.SelectMany(game =>
                {
                    var contents = contentsList[game.Id].ToList();
                    var files = filesList[game.Id].ToList();

                    return GetPreviews(game, contents, files);
                })
                .OrderByDescending(e => e.GameId)
                .ThenByDescending(e => e.PlatformId)
                .ThenByDescending(e => e.ContentNumbers.First())
                .ToList();
        }

        private IEnumerable<RenameContentFilePreview> GetPreviews(Game game, List<Content> contents, List<ContentFile> files)
        {
            foreach (var f in files)
            {
                var file = f;
                var contentsInFile = contents.Where(e => e.ContentFileId == file.Id).ToList();

                if (!contentsInFile.Any())
                {
                    _logger.Warn("File ({0}) is not linked to any contents", file.RelativePath);
                    continue;
                }

                // Without a folder, nothing can be renamed
                if (!_platformPathService.TryGetPath(file, out var contentFilePath))
                {
                    continue;
                }

                var platformId = contentsInFile.First().PlatformId;
                var layout = _elementLayoutService.Read(file, contentFilePath);
                var newPath = _filenameBuilder.BuildFilePath(contentsInFile.First(), game, file, layout.Extension);

                if (!contentFilePath.PathEquals(newPath, StringComparison.Ordinal))
                {
                    yield return new RenameContentFilePreview
                    {
                        GameId = game.Id,
                        PlatformId = platformId,
                        ContentNumbers = contentsInFile.Select(e => e.ContentNumber).ToList(),
                        ContentFileId = file.Id,
                        ExistingPath = file.RelativePath,
                        NewPath = _platformPathService.GetRelativePath(file.PlatformId, newPath)
                    };
                }
            }
        }

        private List<RenamedContentFile> RenameFiles(List<ContentFile> contentFiles, Game game)
        {
            var renamed = new List<RenamedContentFile>();

            foreach (var contentFile in contentFiles)
            {
                var previousRelativePath = contentFile.RelativePath;

                if (!_platformPathService.TryGetPath(contentFile, out var previousPath))
                {
                    _logger.Warn("File not renamed, it is not in the folder of its platform: {0}", previousRelativePath);
                    continue;
                }

                try
                {
                    _logger.Debug("Renaming content file: {0}", contentFile);
                    _contentFileMover.MoveContentFile(contentFile, game);

                    _mediaFileService.Update(contentFile);

                    renamed.Add(new RenamedContentFile
                                {
                                    ContentFile = contentFile,
                                    PreviousRelativePath = previousRelativePath,
                                    PreviousPath = previousPath
                                });

                    _logger.Debug("Renamed content file: {0}", contentFile);

                    _eventAggregator.PublishEvent(new ContentFileRenamedEvent(game, contentFile, previousPath));
                }
                catch (FileAlreadyExistsException ex)
                {
                    _logger.Warn("File not renamed, there is already a file at the destination: {0}", ex.Filename);
                }
                catch (DestinationAlreadyExistsException ex)
                {
                    _logger.Warn("File not renamed: {0}", ex.Message);
                }
                catch (SameFilenameException ex)
                {
                    _logger.Debug("File not renamed, source and destination are the same: {0}", ex.Filename);
                }
                catch (PlatformFolderException ex)
                {
                    _logger.Warn("File not renamed: {0}", ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Failed to rename file {0}", previousPath);
                }
            }

            if (renamed.Any())
            {
                _eventAggregator.PublishEvent(new GameRenamedEvent(game, renamed));
            }

            return renamed;
        }

        public void Execute(RenameFilesCommand message)
        {
            var game = _gameService.GetGame(message.GameId);
            var contentFiles = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Renaming {0} files for {1}", contentFiles.Count, game.Title);
            var renamedFiles = RenameFiles(contentFiles, game);
            _logger.ProgressInfo("{0} selected content files renamed for {1}", renamedFiles.Count, game.Title);
        }

        public void Execute(RenameGamesCommand message)
        {
            _logger.Debug("Renaming all files for selected games");
            var gamesToRename = _gameService.GetGames(message.GameIds);

            foreach (var game in gamesToRename)
            {
                var contentFiles = _mediaFileService.GetFilesByGame(game.Id);
                _logger.ProgressInfo("Renaming all files in game: {0}", game.Title);
                var renamedFiles = RenameFiles(contentFiles, game);
                _logger.ProgressInfo("{0} content files renamed for {1}", renamedFiles.Count, game.Title);
            }
        }
    }
}
