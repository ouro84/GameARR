using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Parser.Model;

// What a release name says about the criteria of a Preference Profile.
// A criterion the name does not mention stays empty: it is never guessed.
public class ReleaseCriteria : IEmbeddedDocument
{
    public List<Language> Languages { get; set; } = [];

    // The name says MULTI without listing the languages
    public bool IsMultiLanguage { get; set; }
    public List<Region> Regions { get; set; } = [];
    public List<string> Formats { get; set; } = [];

    // False means that the name says nothing: no name calls its own dump a bad one
    public bool IsVerifiedDump { get; set; }

    [JsonIgnore]
    [Newtonsoft.Json.JsonIgnore]
    public bool IsEmpty => Languages.Empty() && !IsMultiLanguage && Regions.Empty() && Formats.Empty() && !IsVerifiedDump;

    // Two releases cannot be the same one when both name their regions, or both name their
    // languages, with nothing in common. What a name leaves out contradicts nothing.
    // Formats are not compared: an imported file can take its format from the disk.
    public bool Contradicts(ReleaseCriteria other)
    {
        if (other == null)
        {
            return false;
        }

        return HaveNothingInCommon(GetKnownRegions(this), GetKnownRegions(other)) ||
               (!IsMultiLanguage && !other.IsMultiLanguage && HaveNothingInCommon(Languages, other.Languages));
    }

    // Empty when the name says nothing
    public string GetSummary()
    {
        var values = Languages.Select(l => l.Name)
            .Concat(IsMultiLanguage ? ["MULTI"] : [])
            .Concat(Regions.Select(r => r.GetName()))
            .Concat(Formats)
            .Concat(IsVerifiedDump ? ["Verified dump"] : []);

        return values.ConcatToString();
    }

    public override string ToString()
    {
        return IsEmpty ? "No criteria" : GetSummary();
    }

    private static List<Region> GetKnownRegions(ReleaseCriteria criteria)
    {
        return criteria.Regions.Where(r => r != Region.Unknown).ToList();
    }

    private static bool HaveNothingInCommon<T>(List<T> first, List<T> second)
    {
        return first.Any() && second.Any() && !first.Intersect(second).Any();
    }
}
