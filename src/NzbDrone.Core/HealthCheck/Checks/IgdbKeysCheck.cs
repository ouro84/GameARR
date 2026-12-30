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

            return new HealthCheck(GetType(),
                HealthCheckResult.Error,
                HealthCheckReason.IgdbKeysMissing,
                _localizationService.GetLocalizedString("IgdbKeysMissingHealthCheckMessage"),
                "#igdb-keys-missing");
        }
    }
}
