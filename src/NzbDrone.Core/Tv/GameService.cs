using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IGameService
    {
        Game GetGame(int gameId);
        List<Game> GetGames(IEnumerable<int> gameIds);
        List<Game> FindGames(IEnumerable<int> gameIds);
        Game AddGame(Game newGame);
        List<Game> AddGames(List<Game> newGames);
        Game FindByTvdbId(int tvdbId);
        List<Game> FindByTvRageId(int tvRageId);
        List<Game> FindByImdbId(string imdbId);
        List<Game> FindByTmdbId(int tmdbId);
        List<Game> FindAllByTitle(string title);
        List<Game> FindAllByTitle(string title, int year);
        Game FindByTitleInexact(string title);
        Game FindByPath(string path);
        void DeleteGames(List<int> gameIds, bool deleteFiles, bool addImportListExclusion);
        List<Game> GetAllGames();
        List<Game> GetGamesByStatus(GameStatusType status);
        Dictionary<int, int> AllSeriesTvdbIds();
        Dictionary<int, string> GetAllGamePaths();
        Dictionary<int, List<int>> GetAllGameTags();
        List<Game> AllForTag(int tagId);
        Dictionary<int, int> GetAllGameQualityProfiles();
        Game UpdateGame(Game game, bool updateContentsToMatchPort = true, bool publishUpdatedEvent = true);
        List<Game> UpdateGames(List<Game> games, bool moveFiles);
        Game UpdateGame(Game game, string sourcePath, string destinationPath, bool moveFiles);
        bool GamePathExists(string folder);
        void RemoveAddOptions(Game game);
        bool UpdateAutoTaggingTags(Game game);
        void UpdateTags(List<Game> games);
    }

    public class GameService : IGameService, IHandle<ApplicationStartedEvent>
    {
        private readonly IGameRepository _gameRepository;
        private readonly IEventAggregator _eventAggregator;
        private readonly IContentService _contentService;
        private readonly IBuildGamePaths _gamePathBuilder;
        private readonly IAutoTaggingService _autoTaggingService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public GameService(IGameRepository gameRepository,
                             IEventAggregator eventAggregator,
                             IContentService contentService,
                             IBuildGamePaths gamePathBuilder,
                             IAutoTaggingService autoTaggingService,
                             IManageCommandQueue commandQueueManager,
                             Logger logger)
        {
            _gameRepository = gameRepository;
            _eventAggregator = eventAggregator;
            _contentService = contentService;
            _gamePathBuilder = gamePathBuilder;
            _autoTaggingService = autoTaggingService;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public Game GetGame(int gameId)
        {
            return _gameRepository.Get(gameId);
        }

        public List<Game> GetGames(IEnumerable<int> gameIds)
        {
            return _gameRepository.Get(gameIds).ToList();
        }

        public List<Game> FindGames(IEnumerable<int> gameIds)
        {
            return _gameRepository.FindByIds(gameIds.ToList());
        }

        public Game AddGame(Game newGame)
        {
            _gameRepository.Insert(newGame);
            _eventAggregator.PublishEvent(new GameAddedEvent(GetGame(newGame.Id)));

            return newGame;
        }

        public List<Game> AddGames(List<Game> newGames)
        {
            _gameRepository.InsertMany(newGames);
            _eventAggregator.PublishEvent(new GameImportedEvent(newGames.Select(s => s.Id).ToList()));

            return newGames;
        }

        public Game FindByTvdbId(int tvRageId)
        {
            return _gameRepository.FindByTvdbId(tvRageId);
        }

        public List<Game> FindByTvRageId(int tvRageId)
        {
            return _gameRepository.FindByTvRageId(tvRageId);
        }

        public List<Game> FindByImdbId(string imdbId)
        {
            return _gameRepository.FindByImdbId(imdbId);
        }

        public List<Game> FindByTmdbId(int tmdbId)
        {
            return _gameRepository.FindByTmdbId(tmdbId);
        }

        public List<Game> FindAllByTitle(string title)
        {
            return _gameRepository.FindAllByTitle(title.CleanSeriesTitle());
        }

        public Game FindByTitleInexact(string title)
        {
            // find any game clean title within the provided release title
            var cleanTitle = title.CleanSeriesTitle();
            var list = _gameRepository.FindByTitleInexact(cleanTitle);
            if (!list.Any())
            {
                // no game matched
                return null;
            }

            if (list.Count == 1)
            {
                // return the first game if there is only one
                return list.Single();
            }

            // build ordered list of games by position in the search string
            var query =
                list.SelectMany(game => new[] { game.CleanTitle, game.CleanOriginalTitle }
                        .Where(t => t.IsNotNullOrWhiteSpace())
                        .Select(t => new
                        {
                            position = cleanTitle.IndexOf(t, StringComparison.Ordinal),
                            length = t.Length,
                            game = game
                        }))
                    .Where(s => s.position >= 0)
                    .ToList()
                    .OrderBy(s => s.position)
                    .ThenByDescending(s => s.length)
                    .ToList();

            // get the leftmost game that is the longest
            // games are usually the first thing in release title, so we select the leftmost and longest match
            var match = query.First().game;

            if (query.Skip(1).Any(s => s.position == query[0].position && s.length == query[0].length && s.game != match))
            {
                _logger.Debug("Multiple games equally match title {0}, unable to select one", title);
                return null;
            }

            _logger.Debug("Multiple games matched {0} from title {1}", match.Title, title);
            foreach (var entry in list)
            {
                _logger.Debug("Multiple games match candidate: {0} cleantitle: {1}", entry.Title, entry.CleanTitle);
            }

            return match;
        }

        public Game FindByPath(string path)
        {
            return _gameRepository.FindByPath(path);
        }

        public List<Game> FindAllByTitle(string title, int year)
        {
            return _gameRepository.FindAllByTitle(title.CleanSeriesTitle(), year);
        }

        public void DeleteGames(List<int> gameIds, bool deleteFiles, bool addImportListExclusion)
        {
            var games = _gameRepository.Get(gameIds).ToList();
            _gameRepository.DeleteMany(gameIds);
            _eventAggregator.PublishEvent(new GameDeletedEvent(games, deleteFiles, addImportListExclusion));
        }

        public List<Game> GetAllGames()
        {
            return _gameRepository.All().ToList();
        }

        public List<Game> GetGamesByStatus(GameStatusType status)
        {
            return _gameRepository.FindByStatus(status);
        }

        public Dictionary<int, int> AllSeriesTvdbIds()
        {
            return _gameRepository.AllSeriesTvdbIds();
        }

        public Dictionary<int, string> GetAllGamePaths()
        {
            return _gameRepository.AllGamePaths();
        }

        public Dictionary<int, List<int>> GetAllGameTags()
        {
            return _gameRepository.AllGameTags();
        }

        public Dictionary<int, int> GetAllGameQualityProfiles()
        {
            return _gameRepository.AllGameQualityProfiles();
        }

        public List<Game> AllForTag(int tagId)
        {
            return GetAllGames().Where(s => s.Tags.Contains(tagId))
                                 .ToList();
        }

        // updateContentsToMatchPort is an override for ContentMonitoredService to use so a change via Season pass doesn't get nuked by the ports loop.
        // TODO: Remove when ports are split from game (or we come up with a better way to address this)
        public Game UpdateGame(Game game, bool updateContentsToMatchPort = true, bool publishUpdatedEvent = true)
        {
            var storedGame = GetGame(game.Id);

            var contentMonitoredChanged = false;

            if (updateContentsToMatchPort)
            {
                foreach (var port in game.Ports)
                {
                    var storedPort = storedGame.Ports.FirstOrDefault(s => s.PlatformId == port.PlatformId);

                    if (storedPort != null && port.Monitored != storedPort.Monitored)
                    {
                        _contentService.SetContentMonitoredByPort(game.Id, port.PlatformId, port.Monitored);
                        contentMonitoredChanged = true;
                    }
                }
            }

            // Never update AddOptions when updating a game, keep it the same as the existing stored game.
            game.AddOptions = storedGame.AddOptions;
            UpdateAutoTaggingTags(game);

            var updatedGame = _gameRepository.Update(game);
            if (publishUpdatedEvent)
            {
                _eventAggregator.PublishEvent(new GameEditedEvent(updatedGame, storedGame, contentMonitoredChanged));
            }

            return updatedGame;
        }

        public List<Game> UpdateGames(List<Game> games, bool moveFiles)
        {
            _logger.Debug("Updating {0} games", games.Count);

            var pendingMoveGameIds = GetGameIdsWithPendingMove();
            var moveQueue = new List<BulkMoveGame>();
            string destinationRootFolder = null;

            foreach (var s in games)
            {
                _logger.Trace("Updating: {0}", s.Title);

                if (!s.RootFolderPath.IsNullOrWhiteSpace())
                {
                    if (pendingMoveGameIds.Contains(s.Id))
                    {
                        _logger.Warn("Game '{0}' is already being moved from {1} to {2}, skipping path update.", s.Title, s.Path, s.PendingPath);
                    }
                    else
                    {
                        var updatedPath = _gamePathBuilder.BuildPath(s, !moveFiles);

                        if (moveFiles)
                        {
                            s.PendingPath = updatedPath;
                            moveQueue.Add(new BulkMoveGame { GameId = s.Id, SourcePath = s.Path });
                            destinationRootFolder = s.RootFolderPath;

                            _logger.Trace("Path for '{0}' will be updated from {1} to {2} after files are moved successfully", s.Title, s.Path, updatedPath);
                        }
                        else
                        {
                            s.Path = updatedPath;
                            s.PendingPath = null;

                            _logger.Trace("Changing path for {0} to {1}", s.Title, s.Path);
                        }
                    }
                }
                else
                {
                    _logger.Trace("Not changing path for: {0}", s.Title);
                }

                UpdateAutoTaggingTags(s);
            }

            _gameRepository.UpdateMany(games);
            _logger.Debug("{0} games updated", games.Count);
            _eventAggregator.PublishEvent(new GameBulkEditedEvent(games));

            if (moveQueue.Any())
            {
                _commandQueueManager.Push(new BulkMoveGameCommand
                {
                    DestinationRootFolder = destinationRootFolder,
                    Games = moveQueue
                });
            }

            return games;
        }

        public Game UpdateGame(Game game, string sourcePath, string destinationPath, bool moveFiles)
        {
            var queueMove = false;

            if (GetGameIdsWithPendingMove().Contains(game.Id))
            {
                game.Path = sourcePath;

                _logger.Warn("Game '{0}' is already being moved from {1} to {2}, skipping path update.", game.Title, game.Path, game.PendingPath);
            }
            else if (moveFiles)
            {
                game.Path = sourcePath;
                game.PendingPath = destinationPath;
                queueMove = true;

                _logger.Trace("Path for '{0}' will be updated from {1} to {2} after files are moved successfully", game.Title, game.Path, destinationPath);
            }
            else
            {
                game.Path = destinationPath;
                game.PendingPath = null;

                _logger.Trace("Changing path for {0} to {1}", game.Title, game.Path);
            }

            var updatedGame = UpdateGame(game, true, true);

            if (queueMove)
            {
                _commandQueueManager.Push(new MoveGameCommand
                {
                    GameId = game.Id,
                    SourcePath = sourcePath,
                    DestinationPath = destinationPath
                },
                    trigger: CommandTrigger.Manual);
            }

            return updatedGame;
        }

        private HashSet<int> GetGameIdsWithPendingMove()
        {
            var gameIds = new HashSet<int>();

            foreach (var command in _commandQueueManager.All())
            {
                if (command.Status is not (CommandStatus.Queued or CommandStatus.Started))
                {
                    continue;
                }

                if (command.Body is MoveGameCommand moveCommand)
                {
                    gameIds.Add(moveCommand.GameId);
                }
                else if (command.Body is BulkMoveGameCommand bulkCommand)
                {
                    foreach (var m in bulkCommand.Games)
                    {
                        gameIds.Add(m.GameId);
                    }
                }
            }

            return gameIds;
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(ApplicationStartedEvent message)
        {
            ClearStalePendingPaths();
        }

        private void ClearStalePendingPaths()
        {
            var gamesWithPendingPath = _gameRepository.All()
                .Where(s => s.PendingPath.IsNotNullOrWhiteSpace())
                .ToList();

            if (gamesWithPendingPath.Empty())
            {
                return;
            }

            var pendingMoveGameIds = GetGameIdsWithPendingMove();
            var staleGames = gamesWithPendingPath.Where(s => !pendingMoveGameIds.Contains(s.Id)).ToList();

            if (staleGames.Empty())
            {
                return;
            }

            foreach (var game in staleGames)
            {
                _logger.Warn("Game '{0}' has a stale PendingPath ({1}) left over from an interrupted move, clearing it.", game.Title, game.PendingPath);
                game.PendingPath = null;
            }

            _gameRepository.SetFields(staleGames, s => s.PendingPath);
        }

        public bool GamePathExists(string folder)
        {
            return _gameRepository.GamePathExists(folder);
        }

        public void RemoveAddOptions(Game game)
        {
            _gameRepository.SetFields(game, s => s.AddOptions);
        }

        public bool UpdateAutoTaggingTags(Game game)
        {
            _logger.Trace("Updating tags for {0}", game);

            var tagsAdded = new HashSet<int>();
            var tagsRemoved = new HashSet<int>();
            var changes = _autoTaggingService.GetTagChanges(game);

            foreach (var tag in changes.TagsToRemove)
            {
                if (game.Tags.Contains(tag))
                {
                    game.Tags.Remove(tag);
                    tagsRemoved.Add(tag);
                }
            }

            foreach (var tag in changes.TagsToAdd)
            {
                if (!game.Tags.Contains(tag))
                {
                    game.Tags.Add(tag);
                    tagsAdded.Add(tag);
                }
            }

            if (tagsAdded.Any() || tagsRemoved.Any())
            {
                _logger.Debug("Updated tags for '{0}'. Added: {1}, Removed: {2}", game.Title, tagsAdded.Count, tagsRemoved.Count);

                return true;
            }

            _logger.Debug("Tags not updated for '{0}'", game.Title);

            return false;
        }

        public void UpdateTags(List<Game> games)
        {
            if (games.Count == 0)
            {
                return;
            }

            _gameRepository.SetFields(games, s => s.Tags);
            _eventAggregator.PublishEvent(new GameBulkEditedEvent(games));
        }
    }
}
