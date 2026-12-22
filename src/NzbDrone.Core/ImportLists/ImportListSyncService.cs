using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.ThingiProvider.Events;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.ImportLists
{
    public class ImportListSyncService : IExecute<ImportListSyncCommand>, IHandleAsync<ProviderDeletedEvent<IImportList>>
    {
        private readonly IImportListFactory _importListFactory;
        private readonly IImportListStatusService _importListStatusService;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly IImportListItemService _importListItemService;
        private readonly IFetchAndParseImportList _listFetcherAndParser;
        private readonly ISearchForNewSeries _gameSearchService;
        private readonly IGameService _gameService;
        private readonly IAddGameService _addGameService;
        private readonly IConfigService _configService;
        private readonly ITaskManager _taskManager;
        private readonly Logger _logger;

        public ImportListSyncService(IImportListFactory importListFactory,
            IImportListStatusService importListStatusService,
            IImportListExclusionService importListExclusionService,
            IImportListItemService importListItemService,
            IFetchAndParseImportList listFetcherAndParser,
            ISearchForNewSeries gameSearchService,
            IGameService gameService,
            IAddGameService addGameService,
            IConfigService configService,
            ITaskManager taskManager,
            Logger logger)
        {
            _importListFactory = importListFactory;
            _importListStatusService = importListStatusService;
            _importListExclusionService = importListExclusionService;
            _importListItemService = importListItemService;
            _listFetcherAndParser = listFetcherAndParser;
            _gameSearchService = gameSearchService;
            _gameService = gameService;
            _addGameService = addGameService;
            _configService = configService;
            _taskManager = taskManager;
            _logger = logger;
        }

        private bool AllListsSuccessfulWithAPendingClean()
        {
            var lists = _importListFactory.AutomaticAddEnabled(false);
            var anyRemoved = false;

            foreach (var list in lists)
            {
                var status = _importListStatusService.GetListStatus(list.Definition.Id);

                if (status.DisabledTill.HasValue)
                {
                    // list failed the last time it was synced.
                    return false;
                }

                if (!status.LastInfoSync.HasValue)
                {
                    // list has never been synced.
                    return false;
                }

                anyRemoved |= status.HasRemovedItemSinceLastClean;
            }

            return anyRemoved;
        }

        private void SyncAll()
        {
            if (_importListFactory.AutomaticAddEnabled().Empty())
            {
                _logger.Debug("No import lists with automatic add enabled");

                return;
            }

            _logger.ProgressInfo("Starting Import List Sync");

            var result = _listFetcherAndParser.Fetch();

            var listItems = result.Games.ToList();

            ProcessListItems(listItems);

            RemoveTagsFromGamesNotOnLists();

            TryCleanLibrary();
        }

        private void SyncList(ImportListDefinition definition)
        {
            _logger.ProgressInfo("Starting Import List Refresh for List {0}", definition.Name);

            var result = _listFetcherAndParser.FetchSingleList(definition);

            var listItems = result.Games.ToList();

            ProcessListItems(listItems);

            RemoveTagsFromGamesNotOnLists();

            TryCleanLibrary();
        }

        private void ProcessListItems(List<ImportListItemInfo> items)
        {
            var gamesToAdd = new List<Game>();

            if (items.Count == 0)
            {
                _logger.ProgressInfo("No list items to process");

                return;
            }

            _logger.ProgressInfo("Processing {0} list items", items.Count);

            var reportNumber = 1;

            var excludedTvdbIds = _importListExclusionService.All().Select(e => e.TvdbId).ToHashSet();
            var importLists = _importListFactory.All();

            var existingGameIds = _gameService.AllSeriesTvdbIds().ToDictionary(x => x.Value, x => x.Key);
            var pendingGamesByTvdbId = new Dictionary<int, Game>();

            var existingGamesToUpdate = new Dictionary<int, HashSet<int>>();

            foreach (var item in items)
            {
                _logger.ProgressTrace("Processing list item {0}/{1}", reportNumber, items.Count);

                reportNumber++;

                var importList = importLists.Single(x => x.Id == item.ImportListId);

                if (!importList.EnableAutomaticAdd)
                {
                    continue;
                }

                // Map by IMDb ID if we have it
                if (item.TvdbId <= 0 && item.ImdbId.IsNotNullOrWhiteSpace())
                {
                    var mappedGame = _gameSearchService.SearchForNewSeriesByImdbId(item.ImdbId, importList.Language)
                        .FirstOrDefault();

                    if (mappedGame != null)
                    {
                        item.TvdbId = mappedGame.TvdbId;
                        item.Title = mappedGame?.Title;
                    }
                }

                // Map by TMDb ID if we have it
                if (item.TvdbId <= 0 && item.TmdbId > 0)
                {
                    var mappedGame = _gameSearchService.SearchForNewSeriesByTmdbId(item.TmdbId, importList.Language)
                        .FirstOrDefault();

                    if (mappedGame != null)
                    {
                        item.TvdbId = mappedGame.TvdbId;
                        item.Title = mappedGame?.Title;
                    }
                }

                // Map by AniList ID if we have it
                if (item.TvdbId <= 0 && item.AniListId > 0)
                {
                    var mappedGame = _gameSearchService.SearchForNewSeriesByAniListId(item.AniListId, importList.Language)
                        .FirstOrDefault();

                    if (mappedGame == null)
                    {
                        _logger.Debug("Rejected, unable to find matching TVDB ID for Anilist ID: {0} [{1}]", item.AniListId, item.Title);

                        continue;
                    }

                    item.TvdbId = mappedGame.TvdbId;
                    item.Title = mappedGame.Title;
                }

                // Map by MyAniList ID if we have it
                if (item.TvdbId <= 0 && item.MalId > 0)
                {
                    var mappedGame = _gameSearchService.SearchForNewSeriesByMyAnimeListId(item.MalId, importList.Language)
                        .FirstOrDefault();

                    if (mappedGame == null)
                    {
                        _logger.Debug("Rejected, unable to find matching TVDB ID for MAL ID: {0} [{1}]", item.MalId, item.Title);

                        continue;
                    }

                    item.TvdbId = mappedGame.TvdbId;
                    item.Title = mappedGame.Title;
                }

                if (item.TvdbId == 0)
                {
                    _logger.Debug("[{0}] Rejected, unable to find TVDB ID", item.Title);
                    continue;
                }

                // Check to see if game excluded
                if (excludedTvdbIds.Contains(item.TvdbId))
                {
                    _logger.Debug("{0} [{1}] Rejected due to list exclusion", item.TvdbId, item.Title);
                    continue;
                }

                // Break if Game Exists in DB, if it exists, update the tags with the tags in the import list and move to the next item
                if (existingGameIds.TryGetValue(item.TvdbId, out var existingGameId))
                {
                    QueueTagsOnPendingGames(importList, existingGamesToUpdate, existingGameId);

                    _logger.Debug("{0} [{1}] Rejected, game exists in database", item.TvdbId, item.Title);
                    continue;
                }

                // Append Game if not already in DB or already on add list
                if (!pendingGamesByTvdbId.TryGetValue(item.TvdbId, out var pendingGame))
                {
                    var monitored = importList.ShouldMonitor != MonitorTypes.None;

                    pendingGame = new Game
                    {
                        TvdbId = item.TvdbId,
                        Title = item.Title,
                        Year = item.Year,
                        Monitored = monitored,
                        MonitorNewItems = importList.MonitorNewItems,
                        RootFolderPath = importList.RootFolderPath,
                        QualityProfileId = importList.QualityProfileId,
                        Language = importList.Language,
                        SeasonFolder = importList.SeasonFolder,
                        Ports = item.Seasons,
                        Tags = new HashSet<int>(importList.Tags),
                        AddOptions = new AddGameOptions
                        {
                            SearchForMissingContents = importList.SearchForMissingContents,

                            // If ports are provided use them for syncing monitored status, otherwise use the list setting.
                            Monitor = item.Seasons.Any() ? MonitorTypes.Skip : importList.ShouldMonitor
                        }
                    };

                    pendingGamesByTvdbId.Add(item.TvdbId, pendingGame);
                    gamesToAdd.Add(pendingGame);
                }
                else
                {
                    // Add the tags for the current import list to the existing queued game.
                    foreach (var tag in importList.Tags)
                    {
                        pendingGame.Tags.Add(tag);
                    }
                }
            }

            _addGameService.AddGames(gamesToAdd, true);
            UpdateTagsOnPendingGames(existingGamesToUpdate);

            _logger.ProgressInfo("Import List Sync Completed. Items found: {0}, Games added: {1}", items.Count, gamesToAdd.Count);
        }

        private void QueueTagsOnPendingGames(ImportListDefinition importList, Dictionary<int, HashSet<int>> existingGamesToUpdate, int existingGameId)
        {
            if (importList.TagExisting == TagExistingType.None || importList.Tags.Count == 0)
            {
                return;
            }

            if (existingGamesToUpdate.TryGetValue(existingGameId, out var tagsToAdd))
            {
                foreach (var importListTag in importList.Tags)
                {
                    tagsToAdd.Add(importListTag);
                }
            }
            else
            {
                existingGamesToUpdate.Add(existingGameId, new HashSet<int>(importList.Tags));
            }
        }

        private void UpdateTagsOnPendingGames(Dictionary<int, HashSet<int>> existingGamesToUpdate)
        {
            if (existingGamesToUpdate.Count == 0)
            {
                return;
            }

            var possibleGamesToUpdate = _gameService.GetGames(existingGamesToUpdate.Keys);
            var gamesWithUpdatedTags = new List<Game>();

            foreach (var game in possibleGamesToUpdate)
            {
                var tags = existingGamesToUpdate[game.Id];
                var currentTagsCount = game.Tags.Count;

                foreach (var tag in tags)
                {
                    game.Tags.Add(tag);
                }

                if (currentTagsCount != game.Tags.Count)
                {
                    _logger.Debug("{0} [{1}] tagged existing game", game.TvdbId, game.Title);
                    gamesWithUpdatedTags.Add(game);
                }
            }

            _gameService.UpdateTags(gamesWithUpdatedTags);
        }

        private void RemoveTagsFromGamesNotOnLists()
        {
            var importLists = _importListFactory.All().Where(l => l.EnableAutomaticAdd).ToList();

            var tagsToSync = importLists
                .Where(l => l.TagExisting == TagExistingType.Sync)
                .SelectMany(l => l.Tags)
                .ToHashSet();

            if (tagsToSync.Empty())
            {
                return;
            }

            var listsByTag = tagsToSync.ToDictionary(t => t, t => importLists.Where(l => l.Tags.Contains(t)).ToList());

            tagsToSync.RemoveWhere(tag =>
            {
                var unsyncedList = listsByTag[tag].FirstOrDefault(l => !HasSyncedSuccessfully(l.Id));

                if (unsyncedList != null)
                {
                    _logger.Debug("Not removing tag {0}, import list {1} has not synced successfully", tag, unsyncedList.Name);
                    return true;
                }

                return false;
            });

            if (tagsToSync.Empty())
            {
                return;
            }

            var itemsByList = _importListItemService.GetAllForLists(importLists.Select(l => l.Id).ToList())
                .GroupBy(i => i.ImportListId)
                .ToDictionary(g => g.Key, g => new ListItemIds(g));

            var gamesWithUpdatedTags = new List<Game>();

            foreach (var game in _gameService.GetAllGames())
            {
                var tagsToRemove = game.Tags
                    .Where(tag => tagsToSync.Contains(tag) &&
                                  !listsByTag[tag].Any(l => itemsByList.TryGetValue(l.Id, out var items) && items.Contains(game)))
                    .ToList();

                if (tagsToRemove.Empty())
                {
                    continue;
                }

                game.Tags.ExceptWith(tagsToRemove);

                _logger.Debug("{0} [{1}] no longer on import lists, removed tags", game.TvdbId, game.Title);
                gamesWithUpdatedTags.Add(game);
            }

            _gameService.UpdateTags(gamesWithUpdatedTags);
        }

        private bool HasSyncedSuccessfully(int importListId)
        {
            var status = _importListStatusService.GetListStatus(importListId);

            return !status.DisabledTill.HasValue && status.LastInfoSync.HasValue;
        }

        private class ListItemIds
        {
            private readonly HashSet<int> _tvdbIds;
            private readonly HashSet<string> _imdbIds;
            private readonly HashSet<int> _tmdbIds;
            private readonly HashSet<int> _malIds;
            private readonly HashSet<int> _aniListIds;

            public ListItemIds(IEnumerable<ImportListItemInfo> listItems)
            {
                var items = listItems.ToList();

                _tvdbIds = items.Select(l => l.TvdbId).ToHashSet();
                _imdbIds = items.Where(l => l.ImdbId.IsNotNullOrWhiteSpace()).Select(l => l.ImdbId).ToHashSet();
                _tmdbIds = items.Select(l => l.TmdbId).ToHashSet();
                _malIds = items.Select(l => l.MalId).ToHashSet();
                _aniListIds = items.Select(l => l.AniListId).ToHashSet();
            }

            public bool Contains(Game game)
            {
                return _tvdbIds.Contains(game.TvdbId) ||
                       (game.ImdbId.IsNotNullOrWhiteSpace() && _imdbIds.Contains(game.ImdbId)) ||
                       _tmdbIds.Contains(game.TmdbId) ||
                       game.MalIds.Overlaps(_malIds) ||
                       game.AniListIds.Overlaps(_aniListIds);
            }
        }

        public void Execute(ImportListSyncCommand message)
        {
            if (message.DefinitionId.HasValue)
            {
                SyncList(_importListFactory.Get(message.DefinitionId.Value));
            }
            else
            {
                SyncAll();
            }
        }

        private void TryCleanLibrary()
        {
            if (_configService.ListSyncLevel == ListSyncLevelType.Disabled)
            {
                return;
            }

            if (AllListsSuccessfulWithAPendingClean())
            {
                CleanLibrary();
            }
        }

        private void CleanLibrary()
        {
            if (_configService.ListSyncLevel == ListSyncLevelType.Disabled)
            {
                return;
            }

            var gamesToUpdate = new List<Game>();
            var gamesInLibrary = _gameService.GetAllGames();
            var allListItems = new ListItemIds(_importListItemService.All());

            foreach (var game in gamesInLibrary)
            {
                if (!allListItems.Contains(game))
                {
                    switch (_configService.ListSyncLevel)
                    {
                        case ListSyncLevelType.LogOnly:
                            _logger.Info("{0} was in your library, but not found in your lists --> You might want to unmonitor or remove it", game);
                            break;
                        case ListSyncLevelType.KeepAndUnmonitor when game.Monitored:
                            _logger.Info("{0} was in your library, but not found in your lists --> Keeping in library but unmonitoring it", game);
                            game.Monitored = false;
                            gamesToUpdate.Add(game);
                            break;
                        case ListSyncLevelType.KeepAndTag when !game.Tags.Contains(_configService.ListSyncTag):
                            _logger.Info("{0} was in your library, but not found in your lists --> Keeping in library but tagging it", game);
                            game.Tags.Add(_configService.ListSyncTag);
                            gamesToUpdate.Add(game);
                            break;
                        default:
                            break;
                    }
                }
            }

            _gameService.UpdateGames(gamesToUpdate, false);
            _importListStatusService.MarkListsAsCleaned();
        }

        public void HandleAsync(ProviderDeletedEvent<IImportList> message)
        {
            TryCleanLibrary();
        }
    }
}
