using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Tv
{
    public interface ICheckIfGameShouldBeRefreshed
    {
        bool ShouldRefresh(Game game);
    }

    public class ShouldRefreshGame : ICheckIfGameShouldBeRefreshed
    {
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
                if (game.LastInfoSync < DateTime.UtcNow.AddDays(-30))
                {
                    _logger.Trace("Game {0} last updated more than 30 days ago, should refresh.", game.Title);
                    return true;
                }

                var contents = _contentService.GetContentByGame(game.Id);

                var atLeastOneReleasedContentWithoutTitle = contents.Any(e =>
                    e.PlatformId > 0 &&
                    e.ReleaseDate.HasValue && e.ReleaseDate.Value.Before(DateTime.UtcNow) &&
                    e.Title.Equals("TBA", StringComparison.Ordinal));

                if (atLeastOneReleasedContentWithoutTitle)
                {
                    _logger.Trace("Game {0} with at least one released content with TBA title, should refresh.",
                        game.Title);
                    return true;
                }

                if (game.LastInfoSync >= DateTime.UtcNow.AddHours(-6))
                {
                    _logger.Trace("Game {0} last updated less than 6 hours ago, should not be refreshed.",
                        game.Title);
                    return false;
                }

                if (game.Status != GameStatusType.Ended)
                {
                    _logger.Trace("Game {0} is not ended, should refresh.", game.Title);
                    return true;
                }

                var lastContent = contents.MaxBy(e => e.ReleaseDate);

                if (lastContent != null && lastContent.ReleaseDate > DateTime.UtcNow.AddDays(-30))
                {
                    _logger.Trace("Last content in {0} released less than 30 days ago, should refresh.", game.Title);
                    return true;
                }

                _logger.Trace("Game {0} ended long ago, should not be refreshed.", game.Title);
                return false;
            }
            catch (Exception e)
            {
                _logger.Error(e, "Unable to determine if game should refresh, will try to refresh.");
                return true;
            }
        }
    }
}
