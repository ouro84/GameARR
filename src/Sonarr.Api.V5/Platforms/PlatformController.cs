using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Validation.Paths;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Platforms;

[V5ApiController]
public class PlatformController : RestController<PlatformResource>
{
    private readonly IPlatformService _platformService;

    public PlatformController(IPlatformService platformService,
        ICustomFormatService customFormatService,
        PlatformFolderValidator platformFolderValidator,
        PlatformFolderElementsValidator platformFolderElementsValidator,
        MappedNetworkDriveValidator mappedNetworkDriveValidator,
        PathExistsValidator pathExistsValidator,
        FolderWritableValidator folderWritableValidator)
    {
        _platformService = platformService;

        SharedValidator.RuleFor(p => p.PreferenceProfile!)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .SetValidator(p => new PreferenceProfileResourceValidator(GetDefinition(platformService.GetById(p.Id)).Formats, customFormatService));

        // A folder that is already set may be on a disk that is not plugged in: the rest can still be saved
        SharedValidator.RuleFor(p => p.Path)
            .Cascade(CascadeMode.Stop)
            .IsValidPath()
            .SetValidator(platformFolderValidator)
            .SetValidator(mappedNetworkDriveValidator)
            .SetValidator(pathExistsValidator)
            .SetValidator(folderWritableValidator)
            .When(p => !string.IsNullOrEmpty(p.Path) && p.Path != platformService.GetById(p.Id).Path);

        // An empty path removes the folder. In a rule of its own: a validator keeps the condition of every rule that uses it.
        SharedValidator.RuleFor(p => p.Path)
            .SetValidator(platformFolderElementsValidator)
            .When(p => p.Path != null && p.Path != platformService.GetById(p.Id).Path);
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<PlatformResource>> GetAll()
    {
        return TypedResults.Ok(_platformService.All().ToResource());
    }

    // The catalog owns the key, the name and the ES-DE folder: only the folder and the Preference Profile are updated
    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<PlatformResource>, NotFound> Update([FromBody] PlatformResource resource)
    {
        var platform = _platformService.GetById(resource.Id);

        platform.PreferenceProfile = resource.PreferenceProfile!.ToModel();

        // A value left out of the request is not wanted. Without this, the next start would allow the formats.
        platform.PreferenceProfile.AddMissingValues(GetDefinition(platform), false);

        if (resource.Path != null)
        {
            platform.Path = resource.Path.Length == 0 ? null : resource.Path.GetCleanPath();
        }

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
