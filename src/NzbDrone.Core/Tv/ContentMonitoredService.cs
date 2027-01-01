using NLog;

namespace NzbDrone.Core.Tv
{
    public interface IContentMonitoredService
    {
        void SetContentMonitoredStatus(Game game, MonitoringOptions monitoringOptions);
    }

    public class ContentMonitoredService : IContentMonitoredService
    {
        private readonly IGameService _gameService;
        private readonly IContentService _contentService;
        private readonly Logger _logger;

        public ContentMonitoredService(IGameService gameService, IContentService contentService, Logger logger)
        {
            _gameService = gameService;
            _contentService = contentService;
            _logger = logger;
        }

        public void SetContentMonitoredStatus(Game game, MonitoringOptions monitoringOptions)
        {
            // No option to apply: save the game, only the contents of a port toggled by the caller follow it
            if (monitoringOptions == null || monitoringOptions.Monitor == MonitorTypes.Unknown)
            {
                _gameService.UpdateGame(game);
                return;
            }

            // Skip content level monitoring and use port information when game was added
            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            _logger.Debug("[{0}] Setting content monitored status to {1}", game.Title, monitoringOptions.Monitor);

            var monitoredPorts = _contentService.SetContentMonitoredByGame(game.Id, monitoringOptions.Monitor);

            // A new content can be released on any port, so monitor every port when:
            // - Set to monitor all contents
            // - Set to monitor future contents and the game is released or upcoming
            // Otherwise monitor a port if it has any monitored contents
            // This only decides for a port without a base game yet, UpdateGame makes the others follow theirs
            var monitorEveryPort = monitoringOptions.Monitor == MonitorTypes.All ||
                                   (monitoringOptions.Monitor == MonitorTypes.Future && game.Status is GameStatusType.Released or GameStatusType.Upcoming);

            foreach (var port in game.Ports)
            {
                port.Monitored = monitorEveryPort || monitoredPorts.Contains(port.PlatformId);
            }

            _gameService.UpdateGame(game, false);
        }
    }
}
