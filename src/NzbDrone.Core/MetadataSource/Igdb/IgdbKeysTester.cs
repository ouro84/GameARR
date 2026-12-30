using System.Collections.Generic;
using System.Net;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.MetadataSource.Igdb;

public interface IIgdbKeysTester
{
    NzbDroneValidationResult Test(IgdbKeys keys);
}

public class IgdbKeysTester : IIgdbKeysTester
{
    private readonly IIgdbTokenProvider _tokenProvider;
    private readonly ILocalizationService _localizationService;
    private readonly Logger _logger;

    public IgdbKeysTester(IIgdbTokenProvider tokenProvider, ILocalizationService localizationService, Logger logger)
    {
        _tokenProvider = tokenProvider;
        _localizationService = localizationService;
        _logger = logger;
    }

    public NzbDroneValidationResult Test(IgdbKeys keys)
    {
        return new NzbDroneValidationResult(keys.AreSet ? AskTwitch(keys) : FindMissingKeys(keys));
    }

    private IEnumerable<NzbDroneValidationFailure> FindMissingKeys(IgdbKeys keys)
    {
        if (keys.ClientId.IsNullOrWhiteSpace())
        {
            yield return Failure(nameof(IConfigService.IgdbClientId), "IgdbValidationClientIdRequired");
        }

        if (keys.ClientSecret.IsNullOrWhiteSpace())
        {
            yield return Failure(nameof(IConfigService.IgdbClientSecret), "IgdbValidationClientSecretRequired");
        }
    }

    private NzbDroneValidationFailure[] AskTwitch(IgdbKeys keys)
    {
        try
        {
            _tokenProvider.Test(keys);

            return [];
        }
        catch (IgdbKeysRefusedException ex)
        {
            // Measured on 2026-12-30: 400 for a wrong Client ID, 403 for a wrong Client Secret
            return ex.TwitchStatusCode switch
            {
                HttpStatusCode.BadRequest => [Failure(nameof(IConfigService.IgdbClientId), "IgdbValidationClientIdRefused")],
                HttpStatusCode.Forbidden => [Failure(nameof(IConfigService.IgdbClientSecret), "IgdbValidationClientSecretRefused")],
                _ => [Failure(string.Empty, "IgdbValidationKeysRefused")]
            };
        }
        catch (IgdbException ex)
        {
            _logger.Warn(ex, "Unable to test the IGDB keys");

            return [Failure(string.Empty, "IgdbValidationTwitchUnreachable")];
        }
    }

    // Without the attempted value: the API would send it back, secret included
    private NzbDroneValidationFailure Failure(string propertyName, string messageKey)
    {
        return new NzbDroneValidationFailure(propertyName, _localizationService.GetLocalizedString(messageKey));
    }
}
