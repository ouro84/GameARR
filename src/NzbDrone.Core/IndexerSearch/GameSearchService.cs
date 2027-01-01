using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class GameSearchService : IExecute<GameSearchCommand>
    {
        private readonly IGameService _gameService;
        private readonly IContentService _contentService;
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly IPlatformService _platformService;
        private readonly Logger _logger;

        public GameSearchService(IGameService gameService,
                                   IContentService contentService,
                                   ISearchForReleases releaseSearchService,
                                   IProcessDownloadDecisions processDownloadDecisions,
                                   IPlatformService platformService,
                                   Logger logger)
        {
            _gameService = gameService;
            _contentService = contentService;
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _platformService = platformService;
            _logger = logger;
        }

        public void Execute(GameSearchCommand message)
        {
            var game = _gameService.GetGame(message.GameId);
            var downloadedCount = 0;
            var userInvokedSearch = message.Trigger == CommandTrigger.Manual;
            var searched = new SearchedReleases();

            // The same flags as the RSS sync: a content can be monitored apart from its port
            var platformIds = game.Monitored
                ? _contentService.GetContentByGame(game.Id)
                    .Where(c => c.Monitored)
                    .Select(c => c.PlatformId)
                    .Distinct()
                    .Order()
                    .ToList()
                : new List<int>();

            if (platformIds.Empty())
            {
                _logger.Debug("Nothing is monitored for {0}, skipping search", game.Title);
            }

            foreach (var platformId in platformIds)
            {
                var upgradeAllowed = _platformService.GetById(platformId).PreferenceProfile.UpgradeAllowed;
                var decisions = _releaseSearchService.PortSearch(message.GameId, platformId, !upgradeAllowed, true, userInvokedSearch, false, searched).GetAwaiter().GetResult();
                var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                downloadedCount += processDecisions.Grabbed.Count;
            }

            _logger.ProgressInfo("Game search completed. {0} reports downloaded.", downloadedCount);
        }
    }
}
