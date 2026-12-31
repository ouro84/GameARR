using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Platforms;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Platforms;

[V5ApiController]
public class PlatformController : RestController<PlatformResource>
{
    private readonly IPlatformService _platformService;

    public PlatformController(IPlatformService platformService, ICustomFormatService customFormatService)
    {
        _platformService = platformService;

        SharedValidator.RuleFor(p => p.PreferenceProfile!)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .SetValidator(p => new PreferenceProfileResourceValidator(GetDefinition(platformService.GetById(p.Id)).Formats, customFormatService));
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<PlatformResource>> GetAll()
    {
        return TypedResults.Ok(_platformService.All().ToResource());
    }

    // The catalog owns the key and the name: only the Preference Profile is updated
    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<PlatformResource>, NotFound> Update([FromBody] PlatformResource resource)
    {
        var platform = _platformService.GetById(resource.Id);

        platform.PreferenceProfile = resource.PreferenceProfile!.ToModel();

        // A value left out of the request is not wanted. Without this, the next start would allow the formats.
        platform.PreferenceProfile.AddMissingValues(GetDefinition(platform), false);

        _platformService.Update(platform);

        return TypedAccepted(platform.Id);
    }

    protected override PlatformResource GetResourceById(int id)
    {
        return _platformService.GetById(id).ToResource();
    }

    private static PlatformDefinition GetDefinition(Platform platform)
    {
        return PlatformCatalog.GetByKey(platform.Key);
    }
}
