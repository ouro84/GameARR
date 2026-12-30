using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.Igdb;
using Sonarr.Http;

namespace Sonarr.Api.V5.Settings;

[V5ApiController("settings/metadata")]
public class MetadataSourceSettingsController : SettingsController<MetadataSourceSettingsResource>
{
    private const string PrivateValue = "********";

    private readonly IConfigService _configService;
    private readonly IIgdbKeysProvider _keysProvider;
    private readonly IIgdbKeysTester _keysTester;

    public MetadataSourceSettingsController(IConfigFileProvider configFileProvider,
                                            IConfigService configService,
                                            IIgdbKeysProvider keysProvider,
                                            IIgdbKeysTester keysTester)
        : base(configFileProvider, configService)
    {
        _configService = configService;
        _keysProvider = keysProvider;
        _keysTester = keysTester;
    }

    protected override MetadataSourceSettingsResource ToResource(IConfigFileProvider configFile, IConfigService model)
    {
        var isClientIdFromEnvironment = _keysProvider.IsClientIdFromEnvironment;
        var isClientSecretFromEnvironment = _keysProvider.IsClientSecretFromEnvironment;
        var hasSecret = model.IgdbClientSecret.IsNotNullOrWhiteSpace();

        return new MetadataSourceSettingsResource
        {
            IgdbClientId = isClientIdFromEnvironment ? string.Empty : model.IgdbClientId,
            IgdbClientSecret = hasSecret && !isClientSecretFromEnvironment ? PrivateValue : string.Empty,
            IgdbClientIdFromEnvironment = isClientIdFromEnvironment,
            IgdbClientSecretFromEnvironment = isClientSecretFromEnvironment
        };
    }

    public override Results<Accepted<MetadataSourceSettingsResource>, NotFound> SaveSettings(MetadataSourceSettingsResource resource)
    {
        // The form shows an empty field for a key that comes from the environment: keep the saved one
        resource.IgdbClientId = _keysProvider.IsClientIdFromEnvironment ? _configService.IgdbClientId : ReadClientId(resource);
        resource.IgdbClientSecret = _keysProvider.IsClientSecretFromEnvironment ? _configService.IgdbClientSecret : ReadClientSecret(resource);

        return base.SaveSettings(resource);
    }

    [HttpPost("test")]
    [Consumes("application/json")]
    public NoContent Test([FromBody] MetadataSourceSettingsResource resource)
    {
        var result = _keysTester.Test(_keysProvider.GetKeys(ReadClientId(resource), ReadClientSecret(resource)));

        if (!result.IsValid)
        {
            throw new ValidationException(result.Errors);
        }

        return TypedResults.NoContent();
    }

    private string ReadClientId(MetadataSourceSettingsResource resource)
    {
        return resource.IgdbClientId?.Trim() ?? _configService.IgdbClientId;
    }

    private string ReadClientSecret(MetadataSourceSettingsResource resource)
    {
        return resource.IgdbClientSecret is null or PrivateValue
            ? _configService.IgdbClientSecret
            : resource.IgdbClientSecret.Trim();
    }
}
