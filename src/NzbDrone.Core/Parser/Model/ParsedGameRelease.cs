using System.Collections.Generic;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Parser.Model;

public class ParsedGameRelease
{
    public string ReleaseTitle { get; set; }
    public string GameTitle { get; set; }

    // Key of the Platform in PlatformCatalog, null when unknown
    public string PlatformKey { get; set; }

    // Empty when the name gives no region
    public List<Region> Regions { get; set; } = [];
    public List<Language> Languages { get; set; } = [];

    // The name says MULTI without listing the languages
    public bool IsMultiLanguage { get; set; }
    public List<string> Formats { get; set; } = [];
    public string Version { get; set; }
    public string ReleaseGroup { get; set; }

    // Empty for a release that only repairs another one (CRACKFIX)
    public List<ContentType> Contents { get; set; } = [];
    public bool HasMultipleGames { get; set; }
}
