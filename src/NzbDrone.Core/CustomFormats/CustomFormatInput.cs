using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.CustomFormats
{
    public class CustomFormatInput
    {
        public ParsedContentInfo ContentInfo { get; set; }
        public Game Series { get; set; }
        public long Size { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public List<Language> Languages { get; set; }
        public string Filename { get; set; }
        public ReleaseType ReleaseType { get; set; }

        public CustomFormatInput()
        {
            Languages = new List<Language>();
        }

        // public CustomFormatInput(ParsedContentInfo contentInfo, Series series)
        // {
        //     ContentInfo = contentInfo;
        //     Series = series;
        // }
        //
        // public CustomFormatInput(ParsedContentInfo contentInfo, Series series, long size, List<Language> languages)
        // {
        //     ContentInfo = contentInfo;
        //     Series = series;
        //     Size = size;
        //     Languages = languages;
        // }
        //
        // public CustomFormatInput(ParsedContentInfo contentInfo, Series series, long size, List<Language> languages, string filename)
        // {
        //     ContentInfo = contentInfo;
        //     Series = series;
        //     Size = size;
        //     Languages = languages;
        //     Filename = filename;
        // }
    }
}
