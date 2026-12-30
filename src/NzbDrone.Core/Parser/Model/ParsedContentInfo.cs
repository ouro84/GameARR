using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser.Model
{
    public class ParsedContentInfo
    {
        public string ReleaseTitle { get; set; }
        public string GameTitle { get; set; }
        public GameTitleInfo GameTitleInfo { get; set; }
        public QualityModel Quality { get; set; }
        public List<int> PlatformIds { get; set; } = [];
        public int[] ContentNumbers { get; set; }
        public List<Language> Languages { get; set; }
        public bool FullPort { get; set; }
        public bool IsPartialPort { get; set; }
        public bool IsMultiPort => PlatformIds.Count > 1;
        public bool IsPortExtra { get; set; }
        public bool IsSplitContent { get; set; }
        public bool HasDefaultPlatform { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public string ReleaseTokens { get; set; }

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

        public ParsedContentInfo()
        {
            ContentNumbers = Array.Empty<int>();
            Languages = new List<Language>();
        }

        public ReleaseType ReleaseType
        {
            get
            {
                if (ContentNumbers.Length > 1)
                {
                    return Model.ReleaseType.MultiContent;
                }

                if (ContentNumbers.Length == 1)
                {
                    return Model.ReleaseType.SingleContent;
                }

                if (FullPort)
                {
                    return IsMultiPort ? Model.ReleaseType.MultiPort : Model.ReleaseType.FullPort;
                }

                return Model.ReleaseType.Unknown;
            }
        }

        public override string ToString()
        {
            var contentString = "[Unknown Content]";

            if (FullPort)
            {
                contentString = PlatformIds.Any() ? PlatformIdsFormatter.Format(PlatformIds, "00") : "[Unknown Port]";
            }
            else if (ContentNumbers != null && ContentNumbers.Any())
            {
                contentString = string.Format("S{0:00}E{1}", PlatformIds.FirstOrDefault(), string.Join("-", ContentNumbers.Select(c => c.ToString("00"))));
            }

            return string.Format("{0} - {1} {2}", GameTitle, contentString, Quality);
        }
    }
}
