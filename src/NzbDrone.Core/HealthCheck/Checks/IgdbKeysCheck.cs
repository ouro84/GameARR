using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.Igdb;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(ConfigSavedEvent))]
    public class IgdbKeysCheck : HealthCheckBase
    {
        private readonly IIgdbKeysProvider _keysProvider;

        public IgdbKeysCheck(IIgdbKeysProvider keysProvider, ILocalizationService localizationService)
            : base(localizationService)
        {
            _keysProvider = keysProvider;
        }

        public override HealthCheck Check()
        {
            if (_keysProvider.GetKeys().AreSet)
            {
                return new HealthCheck(GetType());
            }

            // HealthCheckReason is part of the v5 API, which only changes with the settings screen (#3):
            // until it gets a reason of its own, this check borrows the most general one.
            return new HealthCheck(GetType(),
                HealthCheckResult.Error,
                HealthCheckReason.ServerNotification,
                _localizationService.GetLocalizedString("IgdbKeysMissingHealthCheckMessage"),
                "#igdb-keys-missing");
        }
    }
}
