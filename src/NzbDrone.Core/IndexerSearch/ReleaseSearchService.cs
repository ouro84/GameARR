using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public interface ISearchForReleases
    {
        // Searches that share a SearchedReleases query each indexer only once per title
        Task<List<DownloadDecision>> ContentSearch(int contentId, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null);
        Task<List<DownloadDecision>> ContentSearch(Content content, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null);
        Task<List<DownloadDecision>> PortSearch(int gameId, int platformId, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null);
        Task<List<DownloadDecision>> PortSearch(int gameId, int platformId, List<Content> contents, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null);
    }

    public class ReleaseSearchService : ISearchForReleases
    {
        // Each title costs every indexer one more request, and some of them refuse the ones that
        // follow too closely (HTTP 429): the main title, then a French and a regional one
        private const int MaxTitles = 3;

        private readonly IIndexerFactory _indexerFactory;
        private readonly IGameService _gameService;
        private readonly IContentService _contentService;
        private readonly IMakeDownloadDecision _makeDownloadDecision;
        private readonly Logger _logger;

        public ReleaseSearchService(IIndexerFactory indexerFactory,
                                IGameService gameService,
                                IContentService contentService,
                                IMakeDownloadDecision makeDownloadDecision,
                                Logger logger)
        {
            _indexerFactory = indexerFactory;
            _gameService = gameService;
            _contentService = contentService;
            _makeDownloadDecision = makeDownloadDecision;
            _logger = logger;
        }

        public async Task<List<DownloadDecision>> ContentSearch(int contentId, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null)
        {
            var content = _contentService.GetContent(contentId);

            return await ContentSearch(content, userInvokedSearch, interactiveSearch, searched);
        }

        public async Task<List<DownloadDecision>> ContentSearch(Content content, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null)
        {
            var game = _gameService.GetGame(content.GameId);

            return await SearchSingle(game, content, false, userInvokedSearch, interactiveSearch, searched ?? new SearchedReleases());
        }

        public async Task<List<DownloadDecision>> PortSearch(int gameId, int platformId, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null)
        {
            var contents = _contentService.GetContentsByPort(gameId, platformId);

            if (missingOnly)
            {
                contents = contents.Where(e => !e.HasFile).ToList();
            }

            if (contents.Count == 0)
            {
                _logger.Debug("No wanted contents found for platform {0}", platformId);
                return new List<DownloadDecision>();
            }

            return await PortSearch(gameId, platformId, contents, monitoredOnly, userInvokedSearch, interactiveSearch, searched);
        }

        public async Task<List<DownloadDecision>> PortSearch(int gameId, int platformId, List<Content> contents, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched = null)
        {
            searched ??= new SearchedReleases();

            var game = _gameService.GetGame(gameId);

            var downloadDecisions = new List<DownloadDecision>();

            // Group the contents by platform, in 99% of cases this will result in 1 group
            foreach (var contentsInPort in GroupByPlatformId(contents))
            {
                var searchPlatformId = contentsInPort.First().PlatformId;

                if (contentsInPort.Count == 1)
                {
                    var searchSpec = Get<SingleContentSearchCriteria>(game, contentsInPort, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.PlatformId = searchPlatformId;
                    searchSpec.ContentNumber = contentsInPort[0].ContentNumber;

                    var decisions = await Dispatch(searchSpec, searched);
                    downloadDecisions.AddRange(decisions);
                }
                else
                {
                    var searchSpec = Get<PortSearchCriteria>(game, contentsInPort, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.PlatformId = searchPlatformId;

                    var decisions = await Dispatch(searchSpec, searched);
                    downloadDecisions.AddRange(decisions);
                }
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private static List<List<Content>> GroupByPlatformId(List<Content> contents)
        {
            return contents.GroupBy(e => e.PlatformId)
                           .Select(g => g.Distinct().ToList())
                           .ToList();
        }

        private async Task<List<DownloadDecision>> SearchSingle(Game game, Content content, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, SearchedReleases searched)
        {
            var searchSpec = Get<SingleContentSearchCriteria>(game, new List<Content> { content }, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.PlatformId = content.PlatformId;
            searchSpec.ContentNumber = content.ContentNumber;

            var downloadDecisions = await Dispatch(searchSpec, searched);

            return DeDupeDecisions(downloadDecisions);
        }

        private TSpec Get<TSpec>(Game game, List<Content> contents, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Game = game;
            spec.SceneTitles = GetSearchTitles(game);
            spec.Contents = contents;
            spec.MonitoredContentsOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            return spec;
        }

        // An indexer answers with the names that hold every word of the query. A title that adds words
        // to one already searched ("Final Fantasy VII: Advent Children") brings nothing more.
        private static List<string> GetSearchTitles(Game game)
        {
            var titles = new List<string> { game.Title };

            foreach (var title in game.AlternativeTitles.Select(t => t.Title))
            {
                if (titles.Count == MaxTitles)
                {
                    break;
                }

                if (!titles.Any(t => GetWords(t).IsSubsetOf(GetWords(title))))
                {
                    titles.Add(title);
                }
            }

            return titles;
        }

        private static HashSet<string> GetWords(string title)
        {
            return SearchCriteriaBase.GetCleanSceneTitle(title).ToLowerInvariant().Split('+').ToHashSet();
        }

        private async Task<List<DownloadDecision>> Dispatch(SearchCriteriaBase criteriaBase, SearchedReleases searched)
        {
            var indexers = criteriaBase.InteractiveSearch ?
                _indexerFactory.InteractiveSearchEnabled() :
                _indexerFactory.AutomaticSearchEnabled();

            // Filter indexers to untagged indexers and indexers with intersecting tags
            indexers = indexers.Where(i => i.Definition.Tags.Empty() || i.Definition.Tags.Intersect(criteriaBase.Game.Tags).Any()).ToList();

            _logger.ProgressInfo("Searching indexers for {0}. {1} active indexers", criteriaBase, indexers.Count);

            var tasks = indexers.Select(indexer => DispatchIndexer(indexer, criteriaBase, searched));

            var batch = await Task.WhenAll(tasks);

            var reports = batch.SelectMany(x => x).ToList();

            _logger.ProgressDebug("Total of {0} reports were found for {1} from {2} indexers", reports.Count, criteriaBase, indexers.Count);

            // Update the last search time for all contents if at least 1 indexer was searched.
            if (indexers.Any())
            {
                var lastSearchTime = DateTime.UtcNow;
                _logger.Debug("Setting last search time to: {0}", lastSearchTime);

                criteriaBase.Contents.ForEach(e => e.LastSearchTime = lastSearchTime);
                _contentService.UpdateLastSearchTime(criteriaBase.Contents);
            }

            return _makeDownloadDecision.GetSearchDecision(reports, criteriaBase).ToList();
        }

        private async Task<IList<ReleaseInfo>> DispatchIndexer(IIndexer indexer, SearchCriteriaBase criteriaBase, SearchedReleases searched)
        {
            try
            {
                return await searched.Fetch(indexer, criteriaBase);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error while searching for {0}", criteriaBase);
            }

            return Array.Empty<ReleaseInfo>();
        }

        private List<DownloadDecision> DeDupeDecisions(List<DownloadDecision> decisions)
        {
            // De-dupe reports by guid so duplicate results aren't returned. Pick the one with the least rejections and higher indexer priority.
            return decisions.GroupBy(d => d.RemoteContent.Release.Guid)
                .Select(d => d.OrderBy(v => v.Rejections.Count()).ThenBy(v => v.RemoteContent?.Release?.IndexerPriority ?? IndexerDefinition.DefaultPriority).First())
                .ToList();
        }
    }
}
