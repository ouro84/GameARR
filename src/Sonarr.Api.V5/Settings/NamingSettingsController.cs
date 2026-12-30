using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Organizer;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Settings;

[V5ApiController("settings/naming")]
public class NamingSettingsController : RestController<NamingSettingsResource>
{
    private readonly INamingConfigService _namingConfigService;
    private readonly IFilenameSampleService _filenameSampleService;

    public NamingSettingsController(INamingConfigService namingConfigService,
                              IFilenameSampleService filenameSampleService)
    {
        _namingConfigService = namingConfigService;
        _filenameSampleService = filenameSampleService;

        SharedValidator.RuleFor(c => c.StandardContentFormat).ValidContentFormat();
        SharedValidator.RuleFor(c => c.GameFolderFormat).ValidGameFolderFormat();
        SharedValidator.RuleFor(c => c.PortFolderFormat).ValidPortFolderFormat();
        SharedValidator.RuleFor(c => c.CustomColonReplacementFormat).ValidCustomColonReplacement().When(c => c.ColonReplacementFormat == (int)ColonReplacementFormat.Custom);
    }

    protected override NamingSettingsResource GetResourceById(int id)
    {
        return _namingConfigService.GetConfig().ToResource();
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<NamingSettingsResource> GetNamingConfig()
    {
        return TypedResults.Ok(GetResourceById(1));
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<NamingSettingsResource>, NotFound> UpdateNamingConfig([FromBody] NamingSettingsResource resource)
    {
        _namingConfigService.Save(resource.ToModel());

        return TypedAccepted(resource.Id);
    }

    [HttpGet("examples")]
    [Produces("application/json")]
    public Ok<NamingExampleResource> GetExamples([FromQuery] NamingSettingsResource settings)
    {
        if (settings.Id == 0)
        {
            settings = GetResourceById(1);
        }

        var nameSpec = settings.ToModel();
        var sampleResource = new NamingExampleResource();

        if (FileNameValidation.IsValidContentFormat(nameSpec.StandardContentFormat))
        {
            sampleResource.ContentExamples = _filenameSampleService.GetContentSamples(nameSpec);
        }

        if (nameSpec.GameFolderFormat.IsNotNullOrWhiteSpace())
        {
            sampleResource.GameFolderExamples = _filenameSampleService.GetGameFolderSamples(nameSpec);
        }

        if (nameSpec.PortFolderFormat.IsNotNullOrWhiteSpace())
        {
            sampleResource.PortFolderExample = _filenameSampleService.GetPortFolderSample(nameSpec);
        }

        return TypedResults.Ok(sampleResource);
    }
}
