using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Profiles.Qualities;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Profiles.Quality;

[V5ApiController]
public class QualityProfileController : RestController<QualityProfileResource>
{
    private readonly IQualityProfileService _profileService;

    public QualityProfileController(IQualityProfileService profileService)
    {
        _profileService = profileService;
        SharedValidator.RuleFor(c => c.Name).NotEmpty();

        SharedValidator.RuleFor(c => c.Cutoff).ValidCutoff();
        SharedValidator.RuleFor(c => c.Items).ValidItems();

        SharedValidator.RuleFor(c => c)
            .SetValidator(new QualityProfileResourceValidator());
    }

    [RestPostById]
    [Consumes("application/json")]
    public Results<Created<QualityProfileResource>, NotFound> Create([FromBody] QualityProfileResource resource)
    {
        var model = resource.ToModel();
        model = _profileService.Add(model);
        return TypedCreated(model.Id);
    }

    [RestDeleteById]
    public NoContent DeleteProfile(int id)
    {
        _profileService.Delete(id);

        return TypedResults.NoContent();
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<QualityProfileResource>, NotFound> Update([FromBody] QualityProfileResource resource)
    {
        var model = resource.ToModel();

        _profileService.Update(model);

        return TypedAccepted(model.Id);
    }

    protected override QualityProfileResource GetResourceById(int id)
    {
        return _profileService.Get(id).ToResource();
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<QualityProfileResource>> GetAll()
    {
        return TypedResults.Ok(_profileService.All().ToResource());
    }
}
