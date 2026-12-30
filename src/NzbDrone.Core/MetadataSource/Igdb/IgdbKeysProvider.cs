using Microsoft.Extensions.Options;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Options;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.MetadataSource.Igdb;

public interface IIgdbKeysProvider
{
    IgdbKeys GetKeys();
}

public class IgdbKeysProvider : IIgdbKeysProvider
{
    private readonly IgdbOptions _options;
    private readonly IConfigService _configService;

    public IgdbKeysProvider(IOptions<IgdbOptions> options, IConfigService configService)
    {
        _options = options.Value;
        _configService = configService;
    }

    // The environment variables stay out of ConfigService: saving the settings would copy them to the database.
    public IgdbKeys GetKeys()
    {
        return new IgdbKeys(
            _options.ClientId.IsNotNullOrWhiteSpace() ? _options.ClientId : _configService.IgdbClientId,
            _options.ClientSecret.IsNotNullOrWhiteSpace() ? _options.ClientSecret : _configService.IgdbClientSecret);
    }
}
