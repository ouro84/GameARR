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
    public bool IsEmpty => Languages.Empty() && !IsMultiLanguage && Regions.Empty() && Formats.Empty() && !IsVerifiedDump;

    public override string ToString()
    {
        var values = Languages.Select(l => l.Name)
            .Concat(IsMultiLanguage ? ["MULTI"] : [])
            .Concat(Regions.Select(r => r.GetName()))
            .Concat(Formats)
            .Concat(IsVerifiedDump ? ["Verified dump"] : [])
            .ToList();

        return values.Any() ? values.ConcatToString() : "No criteria";
    }
}
