using Microsoft.Extensions.Options;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Options;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.MetadataSource.Igdb;

public interface IIgdbKeysProvider
{
    bool IsClientIdFromEnvironment { get; }
    bool IsClientSecretFromEnvironment { get; }

    IgdbKeys GetKeys();

    // The keys a form would give once saved: the environment variables still come first
    IgdbKeys GetKeys(string clientId, string clientSecret);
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

    public bool IsClientIdFromEnvironment => _options.ClientId.IsNotNullOrWhiteSpace();
    public bool IsClientSecretFromEnvironment => _options.ClientSecret.IsNotNullOrWhiteSpace();

    // The environment variables stay out of ConfigService: saving the settings would copy them to the database.
    public IgdbKeys GetKeys()
    {
        return GetKeys(_configService.IgdbClientId, _configService.IgdbClientSecret);
    }

    public IgdbKeys GetKeys(string clientId, string clientSecret)
    {
        return new IgdbKeys(
            IsClientIdFromEnvironment ? _options.ClientId : clientId,
            IsClientSecretFromEnvironment ? _options.ClientSecret : clientSecret);
    }
}
