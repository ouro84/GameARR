using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser.Model
{
    public class ParsedContentInfo
    {
        public string ReleaseTitle { get; set; }
        public string GameTitle { get; set; }
        public QualityModel Quality { get; set; }
        public List<Language> Languages { get; set; } = [];
        public string ReleaseGroup { get; set; }

        // Key of the Platform in PlatformCatalog, null when unknown
        public string PlatformKey { get; set; }

        // Empty when the name gives no region
        public List<Region> Regions { get; set; } = [];

        // The name says MULTI without listing the languages
        public bool IsMultiLanguage { get; set; }
        public List<string> Formats { get; set; } = [];
        public string Version { get; set; }

        // Empty for a release that only repairs another one (CRACKFIX)
        public List<ContentType> Contents { get; set; } = [];
        public bool HasMultipleGames { get; set; }
        public bool IsRecomp { get; set; }
        public bool IsMacOrLinux { get; set; }

        public override string ToString()
        {
            return $"{GameTitle} - {PlatformKey ?? "[Unknown Platform]"} {Quality}";
        }
    }
}
