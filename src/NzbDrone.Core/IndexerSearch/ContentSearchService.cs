using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class ContentSearchService : IExecute<ContentSearchCommand>,
                                        IExecute<MissingContentSearchCommand>,
                                        IExecute<CutoffUnmetContentSearchCommand>
    {
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly IContentService _contentService;
        private readonly IContentCutoffService _contentCutoffService;
        private readonly IQueueService _queueService;
        private readonly Logger _logger;

        public ContentSearchService(ISearchForReleases releaseSearchService,
                                    IProcessDownloadDecisions processDownloadDecisions,
                                    IContentService contentService,
                                    IContentCutoffService contentCutoffService,
                                    IQueueService queueService,
                                    Logger logger)
        {
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _contentService = contentService;
            _contentCutoffService = contentCutoffService;
            _queueService = queueService;
            _logger = logger;
        }

        private async Task SearchForBulkContents(List<Content> contents, bool monitoredOnly, bool userInvokedSearch)
        {
            _logger.ProgressInfo("Performing search for {0} contents", contents.Count);
            var downloadedCount = 0;
            var groups = new List<ContentSearchGroup>();

            foreach (var games in contents.GroupBy(e => e.GameId))
            {
                foreach (var port in games.Select(e => e).GroupBy(e => e.PlatformId))
                {
                    groups.Add(new ContentSearchGroup
                    {
                        GameId = games.Key,
                        PlatformId = port.Key,
                        Contents = port.ToList()
                    });
                }
            }

            // The ports of a game are searched in a row, so that they share the releases found
            foreach (var gameGroups in groups.OrderBy(g => g.Contents.Min(e => e.LastSearchTime ?? DateTime.MinValue)).GroupBy(g => g.GameId))
            {
                var searched = new SearchedReleases();

                foreach (var group in gameGroups)
                {
                    List<DownloadDecision> decisions;

                    var gameId = group.GameId;
                    var platformId = group.PlatformId;
                    var groupContents = group.Contents;

                    if (groupContents.Count > 1)
                    {
                        try
                        {
                            decisions = await _releaseSearchService.PortSearch(gameId, platformId, groupContents, monitoredOnly, userInvokedSearch, false, searched);
                        }
                        catch (Exception ex)
                        {
                            _logger.Error(ex, "Unable to search for contents of platform {0} of [{1}]", platformId, gameId);
                            continue;
                        }
                    }
                    else
                    {
                        var content = groupContents.First();

                        try
                        {
                            decisions = await _releaseSearchService.ContentSearch(content, userInvokedSearch, false, searched);
                        }
                        catch (Exception ex)
                        {
                            _logger.Error(ex, "Unable to search for content: [{0}]", content);
                            continue;
                        }
                    }

                    var processed = await _processDownloadDecisions.ProcessDecisions(decisions);

                    downloadedCount += processed.Grabbed.Count;
                }
            }

            _logger.ProgressInfo("Completed search for {0} contents. {1} reports downloaded.", contents.Count, downloadedCount);
        }

        private bool IsMonitored(bool contentMonitored, bool gameMonitored)
        {
            return contentMonitored && gameMonitored;
        }

        public void Execute(ContentSearchCommand message)
        {
            var searched = new SearchedReleases();

            foreach (var contentId in message.ContentIds)
            {
                var decisions = _releaseSearchService.ContentSearch(contentId, message.Trigger == CommandTrigger.Manual, false, searched).GetAwaiter().GetResult();
                var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

                _logger.ProgressInfo("Content search completed. {0} reports downloaded.", processed.Grabbed.Count);
            }
        }

        public void Execute(MissingContentSearchCommand message)
        {
            var monitored = message.Monitored;
            List<Content> contents;

            if (message.GameId.HasValue)
            {
                contents = _contentService.GetContentByGame(message.GameId.Value)
                                          .Where(e => e.Monitored == monitored &&
                                                 !e.HasFile &&
                                                 e.ReleaseDate.HasValue &&
                                                 e.ReleaseDate.Value.Before(DateTime.UtcNow))
                                          .ToList();
            }
            else
            {
                var pagingSpec = new PagingSpec<Content>
                                 {
                                     Page = 1,
                                     PageSize = 1000000,
                                     SortDirection = SortDirection.Ascending,
                                     SortKey = "Id"
                                 };

                if (monitored)
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Game.Monitored == true);
                }
                else
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Game.Monitored == false);
                }

                if (message.GameIds?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.GameIds.Contains(e.GameId));
                }

                if (message.QualityProfileIds?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.QualityProfileIds.Contains(e.Game.QualityProfileId));
                }

                contents = _contentService.ContentsWithoutFiles(pagingSpec, message.GameTags).Records.ToList();
            }

            var queue = GetQueuedContentIds();
            var missing = contents.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkContents(missing, monitored, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }

        public void Execute(CutoffUnmetContentSearchCommand message)
        {
            var monitored = message.Monitored;

            var pagingSpec = new PagingSpec<Content>
                             {
                                 Page = 1,
                                 PageSize = 100000,
                                 SortDirection = SortDirection.Ascending,
                                 SortKey = "Id"
                             };

            if (message.GameId.HasValue)
            {
                var gameId = message.GameId.Value;
                pagingSpec.FilterExpressions.Add(v => v.GameId == gameId);
            }

            if (monitored)
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Game.Monitored == true);
            }
            else
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Game.Monitored == false);
            }

            if (message.GameIds?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.GameIds.Contains(e.GameId));
            }

            if (message.QualityProfileIds?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.QualityProfileIds.Contains(e.Game.QualityProfileId));
            }

            var contents = _contentCutoffService.ContentsWhereCutoffUnmet(pagingSpec, message.GameTags, message.Quality).Records.ToList();
            var queue = GetQueuedContentIds();
            var cutoffUnmet = contents.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkContents(cutoffUnmet, monitored, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }

        private List<int> GetQueuedContentIds()
        {
            return _queueService.GetQueue()
                .Where(q => q.Contents.Any())
                .SelectMany(q => q.Contents.Select(e => e.Id))
                .ToList();
        }
    }
}
