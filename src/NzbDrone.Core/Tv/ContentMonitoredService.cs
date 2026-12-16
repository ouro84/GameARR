using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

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
            // Update the game without changing the contents
            if (monitoringOptions == null)
            {
                _gameService.UpdateGame(game, false);
                return;
            }

            // Fallback for v2 endpoints
            if (monitoringOptions.Monitor == MonitorTypes.Unknown)
            {
                LegacySetContentMonitoredStatus(game, monitoringOptions);
                return;
            }

            // Skip content level monitoring and use port information when game was added
            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            var firstSeason = game.Ports.Select(s => s.PlatformId).Where(s => s > 0).MinOrDefault();
            var lastSeason = game.Ports.Select(s => s.PlatformId).MaxOrDefault();

            _logger.Debug("[{0}] Setting content monitored status to {1}", game.Title, monitoringOptions.Monitor);

            var monitoredPorts = _contentService.SetContentMonitoredByGame(game.Id, monitoringOptions.Monitor, firstSeason, lastSeason);

            foreach (var port in game.Ports)
            {
                var platformId = port.PlatformId;

                // Monitor the last season when:
                // - Not specials
                // - The latest season
                // - Set to monitor all contents
                // - Set to monitor future episodes and series is continuing or not yet aired
                if (platformId > 0 &&
                    platformId == lastSeason &&
                    (monitoringOptions.Monitor == MonitorTypes.All ||
                     (monitoringOptions.Monitor == MonitorTypes.Future && game.Status is GameStatusType.Continuing or GameStatusType.Upcoming)))
                {
                    port.Monitored = true;
                }
                else if (platformId == firstSeason && monitoringOptions.Monitor == MonitorTypes.Pilot)
                {
                    // Don't monitor season 1 if only the pilot episode is monitored
                    port.Monitored = false;
                }
                else if (monitoredPorts.Contains(platformId))
                {
                    // Monitor the port if it has any monitor contents
                    port.Monitored = true;
                }

                // Don't monitor the port
                else
                {
                    port.Monitored = false;
                }
            }

            _gameService.UpdateGame(game, false);
        }

        private void LegacySetContentMonitoredStatus(Game game, MonitoringOptions monitoringOptions)
        {
            _logger.Debug("[{0}] Setting content monitored status.", game.Title);

            var contents = _contentService.GetContentByGame(game.Id);

            if (monitoringOptions.IgnoreContentsWithFiles)
            {
                _logger.Debug("Unmonitoring Contents with Files");
                ToggleContentsMonitoredState(contents.Where(e => e.HasFile), false);
            }
            else
            {
                _logger.Debug("Monitoring Contents with Files");
                ToggleContentsMonitoredState(contents.Where(e => e.HasFile), true);
            }

            if (monitoringOptions.IgnoreContentsWithoutFiles)
            {
                _logger.Debug("Unmonitoring Contents without Files");
                ToggleContentsMonitoredState(contents.Where(e => !e.HasFile && e.ReleaseDate.HasValue && e.ReleaseDate.Value.Before(DateTime.UtcNow)), false);
            }
            else
            {
                _logger.Debug("Monitoring Contents without Files");
                ToggleContentsMonitoredState(contents.Where(e => !e.HasFile && e.ReleaseDate.HasValue && e.ReleaseDate.Value.Before(DateTime.UtcNow)), true);
            }

            var lastSeason = game.Ports.Select(s => s.PlatformId).MaxOrDefault();

            foreach (var s in game.Ports)
            {
                var port = s;

                // If the port is unmonitored we should unmonitor all contents in that port

                if (!port.Monitored)
                {
                    _logger.Debug("Unmonitoring all contents in port {0}", port.PlatformId);
                    ToggleContentsMonitoredState(contents.Where(e => e.PlatformId == port.PlatformId), false);
                }

                // If the season is not the latest season and all it's episodes are unmonitored the season will be unmonitored

                if (port.PlatformId < lastSeason)
                {
                    if (contents.Where(e => e.PlatformId == port.PlatformId).All(e => !e.Monitored))
                    {
                        _logger.Debug("Unmonitoring port {0} because all contents are not monitored", port.PlatformId);
                        port.Monitored = false;
                    }
                }
            }

            _contentService.UpdateContents(contents);

            _gameService.UpdateGame(game, false);
        }

        private void ToggleContentsMonitoredState(IEnumerable<Content> contents, bool monitored)
        {
            foreach (var content in contents)
            {
                content.Monitored = monitored;
            }
        }

        private void ToggleContentsMonitoredState(List<Content> contents, Func<Content, bool> predicate)
        {
            ToggleContentsMonitoredState(contents.Where(predicate), true);
            ToggleContentsMonitoredState(contents.Where(e => !predicate(e)), false);
        }
    }
}
