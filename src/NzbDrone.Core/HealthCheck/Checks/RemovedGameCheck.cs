using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(GameUpdatedEvent))]
    [CheckOn(typeof(GameDeletedEvent))]
    [CheckOn(typeof(GameRefreshCompleteEvent))]
    public class RemovedGameCheck : HealthCheckBase, ICheckOnCondition<GameUpdatedEvent>, ICheckOnCondition<GameDeletedEvent>
    {
        private readonly IGameService _gameService;

        public RemovedGameCheck(IGameService gameService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _gameService = gameService;
        }

        public override HealthCheck Check()
        {
            var deletedGames = _gameService.GetGamesByStatus(GameStatusType.Deleted);

            if (deletedGames.Empty())
            {
                return new HealthCheck(GetType());
            }

            var gamesText = deletedGames.Select(s => $"{s.Title} (tvdbid {s.TvdbId})").Join(", ");

            if (deletedGames.Count == 1)
            {
                return new HealthCheck(GetType(),
                    HealthCheckResult.Error,
                    HealthCheckReason.RemovedGameSingle,
                    _localizationService.GetLocalizedString("RemovedGameSingleRemovedHealthCheckMessage", new Dictionary<string, object>
                    {
                        { "games", gamesText }
                    }),
                    "#series-removed-from-thetvdb");
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Error,
                HealthCheckReason.RemovedGameMultiple,
                _localizationService.GetLocalizedString("RemovedGameMultipleRemovedHealthCheckMessage", new Dictionary<string, object>
                {
                    { "games", gamesText }
                }),
                "#series-removed-from-thetvdb");
        }

        public bool ShouldCheckOnEvent(GameDeletedEvent deletedEvent)
        {
            return deletedEvent.Games.Any(s => s.Status == GameStatusType.Deleted);
        }

        public bool ShouldCheckOnEvent(GameUpdatedEvent updatedEvent)
        {
            return updatedEvent.Game.Status == GameStatusType.Deleted;
        }
    }
}
