using System;
using System.Linq;
using NLog;

namespace NzbDrone.Core.Tv
{
    public interface ICheckIfGameShouldBeRefreshed
    {
        bool ShouldRefresh(Game game);
    }

    public class ShouldRefreshGame : ICheckIfGameShouldBeRefreshed
    {
        // The task runs every 12 hours: waiting for a full day would often mean 36 hours
        private static readonly TimeSpan DailyInterval = TimeSpan.FromHours(23);
        private static readonly TimeSpan DefaultInterval = TimeSpan.FromDays(14);
        private static readonly TimeSpan RecentRelease = TimeSpan.FromDays(30);

        private readonly IContentService _contentService;
        private readonly Logger _logger;

        public ShouldRefreshGame(IContentService contentService, Logger logger)
        {
            _contentService = contentService;
            _logger = logger;
        }

        public bool ShouldRefresh(Game game)
        {
            try
            {
                if (!game.LastInfoSync.HasValue)
                {
                    _logger.Trace("Game {0} was never updated, should refresh.", game.Title);
                    return true;
                }

                var interval = IsUpcomingOrRecent(game) ? DailyInterval : DefaultInterval;
                var shouldRefresh = game.LastInfoSync.Value <= DateTime.UtcNow - interval;

                _logger.Trace("Game {0} last updated {1}, to refresh after {2}: {3}.", game.Title, game.LastInfoSync, interval, shouldRefresh);

                return shouldRefresh;
            }
            catch (Exception e)
            {
                _logger.Error(e, "Unable to determine if game should refresh, will try to refresh.");
                return true;
            }
        }

        private bool IsUpcomingOrRecent(Game game)
        {
            if (game.Status == GameStatusType.Upcoming)
            {
                return true;
            }

            var firstRelease = _contentService.GetContentByGame(game.Id)
                .Where(c => c.ContentNumber == Content.BaseGameNumber)
                .Min(c => c.ReleaseDate);

            return firstRelease > DateTime.UtcNow - RecentRelease;
        }
    }
}
