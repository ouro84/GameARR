using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.Profiles.Preferences;

// Decides which releases of a Platform are accepted, ranked first and allowed to replace a file.
// The lists run from the most to the least wanted value.
public class PreferenceProfile : IEmbeddedDocument
{
    private static readonly Language[] DefaultLanguages = [Language.French, Language.English];
    private static readonly Region[] DefaultRegions = [Region.Europe, Region.France, Region.World, Region.Usa, Region.Japan];

    public static IReadOnlyList<Language> KnownLanguages { get; } = Language.All.Where(l => l != Language.Unknown && l != Language.Original).ToList();
    public static IReadOnlyList<Region> KnownRegions { get; } = Enum.GetValues<Region>().Where(r => r != Region.Unknown).ToList();

    public List<PreferenceItem<Language>> Languages { get; set; } = [];
    public List<PreferenceItem<Region>> Regions { get; set; } = [];
    public List<PreferenceItem<string>> Formats { get; set; } = [];
    public bool PreferVerifiedDump { get; set; }
    public bool UpgradeAllowed { get; set; }
    public int MinCustomFormatScore { get; set; }
    public List<ProfileFormatItem> CustomFormatItems { get; set; } = [];

    public static PreferenceProfile CreateDefault(PlatformDefinition platform)
    {
        var profile = new PreferenceProfile
        {
            Languages = DefaultLanguages.Select(Allow).ToList(),
            Regions = DefaultRegions.Select(Allow).ToList(),
            Formats = platform.Formats.OrderBy(platform.IsUnreadableByEsDe).Select(Allow).ToList(),
            PreferVerifiedDump = true,
            UpgradeAllowed = true
        };

        profile.AddMissingValues(platform);

        return profile;
    }

    // Adds the values that the profile does not list yet, after the others. Only a format can start allowed.
    public void AddMissingValues(PlatformDefinition platform, bool allowFormats = true)
    {
        AddMissing(Languages, KnownLanguages, false);
        AddMissing(Regions, KnownRegions, false);
        AddMissing(Formats, platform.Formats, allowFormats);
    }

    public void AddMissingCustomFormats(IEnumerable<CustomFormat> customFormats)
    {
        var missing = customFormats.Where(c => CustomFormatItems.All(i => i.Format.Id != c.Id));

        CustomFormatItems.InsertRange(0, missing.Select(c => new ProfileFormatItem { Format = c, Score = 0 }).ToList());
    }

    public int CalculateCustomFormatScore(List<CustomFormat> formats)
    {
        return CustomFormatItems.Where(x => formats.Contains(x.Format)).Sum(x => x.Score);
    }

    private static PreferenceItem<T> Allow<T>(T value)
    {
        return new PreferenceItem<T> { Value = value, Allowed = true };
    }

    private static void AddMissing<T>(List<PreferenceItem<T>> items, IEnumerable<T> values, bool allowed)
    {
        items.AddRange(values.Except(items.Select(i => i.Value)).Select(v => new PreferenceItem<T> { Value = v, Allowed = allowed }).ToList());
    }
}
