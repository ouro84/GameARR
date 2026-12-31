using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Preferences;
using Sonarr.Api.V5.Profiles;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Platforms;

public class PlatformResource : RestResource
{
    public string? Key { get; set; }
    public string? Name { get; set; }

    // In a PUT, null leaves the folder as it is, so that a client that ignores it does not remove it. An empty text removes it.
    public string? Path { get; set; }

    // The name that ES-DE gives to the folder, null when it is not known
    public string? EsDeFolder { get; set; }
    public PreferenceProfileResource? PreferenceProfile { get; set; }
}

public class PreferenceProfileResource
{
    public List<PreferredLanguageResource> Languages { get; set; } = [];
    public List<PreferredRegionResource> Regions { get; set; } = [];
    public List<PreferredFormatResource> Formats { get; set; } = [];
    public bool PreferVerifiedDump { get; set; }
    public bool UpgradeAllowed { get; set; }
    public int MinCustomFormatScore { get; set; }
    public List<ProfileFormatItemResource> CustomFormatItems { get; set; } = [];
}

public class PreferredLanguageResource
{
    public Language? Language { get; set; }
    public bool Allowed { get; set; }
}

public class PreferredRegionResource
{
    public Region Region { get; set; }
    public bool Allowed { get; set; }
}

public class PreferredFormatResource
{
    public string? Format { get; set; }
    public bool Allowed { get; set; }
}

public static class PlatformResourceMapper
{
    public static PlatformResource ToResource(this Platform model)
    {
        return new PlatformResource
        {
            Id = model.Id,
            Key = model.Key,
            Name = model.Name,
            Path = model.Path,
            EsDeFolder = PlatformCatalog.All.SingleOrDefault(p => p.Key == model.Key)?.EsDeFolder,
            PreferenceProfile = model.PreferenceProfile.ToResource()
        };
    }

    public static List<PlatformResource> ToResource(this IEnumerable<Platform> models)
    {
        return models.Select(ToResource).ToList();
    }

    public static PreferenceProfileResource ToResource(this PreferenceProfile model)
    {
        return new PreferenceProfileResource
        {
            Languages = model.Languages.ConvertAll(i => new PreferredLanguageResource { Language = i.Value, Allowed = i.Allowed }),
            Regions = model.Regions.ConvertAll(i => new PreferredRegionResource { Region = i.Value, Allowed = i.Allowed }),
            Formats = model.Formats.ConvertAll(i => new PreferredFormatResource { Format = i.Value, Allowed = i.Allowed }),
            PreferVerifiedDump = model.PreferVerifiedDump,
            UpgradeAllowed = model.UpgradeAllowed,
            MinCustomFormatScore = model.MinCustomFormatScore,
            CustomFormatItems = model.CustomFormatItems.ConvertAll(ProfileFormatItemResourceMapper.ToResource)
        };
    }

    public static PreferenceProfile ToModel(this PreferenceProfileResource resource)
    {
        return new PreferenceProfile
        {
            Languages = resource.Languages.ConvertAll(i => new PreferenceItem<Language> { Value = (Language)i.Language!.Id, Allowed = i.Allowed }),
            Regions = resource.Regions.ConvertAll(i => new PreferenceItem<Region> { Value = i.Region, Allowed = i.Allowed }),
            Formats = resource.Formats.ConvertAll(i => new PreferenceItem<string> { Value = i.Format!, Allowed = i.Allowed }),
            PreferVerifiedDump = resource.PreferVerifiedDump,
            UpgradeAllowed = resource.UpgradeAllowed,
            MinCustomFormatScore = resource.MinCustomFormatScore,
            CustomFormatItems = resource.CustomFormatItems.ConvertAll(ProfileFormatItemResourceMapper.ToModel)
        };
    }
}
