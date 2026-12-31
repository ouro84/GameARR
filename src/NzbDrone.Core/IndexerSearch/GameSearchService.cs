using System;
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

            if (game.Ports.None(s => s.Monitored))
            {
                _logger.Debug("No ports of {0} are monitored, searching for all monitored contents", game.Title);

                var contents = _contentService.GetContentByGame(game.Id)
                    .Where(e => e.Monitored &&
                                !e.HasFile &&
                                e.ReleaseDate.HasValue &&
                                e.ReleaseDate.Value.Before(DateTime.UtcNow))
                    .ToList();

                foreach (var content in contents)
                {
                    var decisions = _releaseSearchService.ContentSearch(content, userInvokedSearch, false, searched).GetAwaiter().GetResult();
                    var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                    downloadedCount += processDecisions.Grabbed.Count;
                }
            }
            else
            {
                foreach (var port in game.Ports.OrderBy(s => s.PlatformId))
                {
                    if (!port.Monitored)
                    {
                        _logger.Debug("Platform {0} of {1} is not monitored, skipping search", port.PlatformId, game.Title);
                        continue;
                    }

                    var upgradeAllowed = _platformService.GetById(port.PlatformId).PreferenceProfile.UpgradeAllowed;
                    var decisions = _releaseSearchService.PortSearch(message.GameId, port.PlatformId, !upgradeAllowed, true, userInvokedSearch, false, searched).GetAwaiter().GetResult();
                    var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                    downloadedCount += processDecisions.Grabbed.Count;
                }
            }

            _logger.ProgressInfo("Game search completed. {0} reports downloaded.", downloadedCount);
        }
    }
}
