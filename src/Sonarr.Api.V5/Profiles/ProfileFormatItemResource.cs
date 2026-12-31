using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Profiles;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Profiles;

public class ProfileFormatItemResource : RestResource
{
    public int Format { get; set; }
    public string? Name { get; set; }
    public int Score { get; set; }
}

public static class ProfileFormatItemResourceMapper
{
    public static ProfileFormatItemResource ToResource(this ProfileFormatItem model)
    {
        return new ProfileFormatItemResource
        {
            Format = model.Format.Id,
            Name = model.Format.Name,
            Score = model.Score
        };
    }

    public static ProfileFormatItem ToModel(this ProfileFormatItemResource resource)
    {
        return new ProfileFormatItem
        {
            Format = new CustomFormat { Id = resource.Format },
            Score = resource.Score
        };
    }
}
