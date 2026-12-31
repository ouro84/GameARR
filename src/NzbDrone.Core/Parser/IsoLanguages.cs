using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Parser
{
    public static class IsoLanguages
    {
        private static readonly HashSet<IsoLanguage> All = new HashSet<IsoLanguage>
                                                           {
                                                               new IsoLanguage("en", "", Language.English),
                                                               new IsoLanguage("fr", "fr", Language.French),
                                                               new IsoLanguage("es", "", Language.Spanish),
                                                               new IsoLanguage("de", "de", Language.German),
                                                               new IsoLanguage("it", "", Language.Italian),
                                                               new IsoLanguage("da", "", Language.Danish),
                                                               new IsoLanguage("nl", "", Language.Dutch),
                                                               new IsoLanguage("ja", "", Language.Japanese),
                                                               new IsoLanguage("is", "", Language.Icelandic),
                                                               new IsoLanguage("zh", "cn", Language.Chinese),
                                                               new IsoLanguage("ru", "", Language.Russian),
                                                               new IsoLanguage("pl", "", Language.Polish),
                                                               new IsoLanguage("vi", "", Language.Vietnamese),
                                                               new IsoLanguage("sv", "", Language.Swedish),
                                                               new IsoLanguage("no", "", Language.Norwegian),
                                                               new IsoLanguage("fi", "", Language.Finnish),
                                                               new IsoLanguage("tr", "", Language.Turkish),
                                                               new IsoLanguage("pt", "pt", Language.Portuguese),
                                                               new IsoLanguage("nl", "", Language.Flemish),
                                                               new IsoLanguage("el", "", Language.Greek),
                                                               new IsoLanguage("ko", "", Language.Korean),
                                                               new IsoLanguage("hu", "", Language.Hungarian),
                                                               new IsoLanguage("he", "", Language.Hebrew),
                                                               new IsoLanguage("lt", "", Language.Lithuanian),
                                                               new IsoLanguage("cs", "", Language.Czech),
                                                               new IsoLanguage("ar", "", Language.Arabic),
                                                               new IsoLanguage("hi", "", Language.Hindi),
                                                               new IsoLanguage("bg", "", Language.Bulgarian),
                                                               new IsoLanguage("ml", "", Language.Malayalam),
                                                               new IsoLanguage("uk", "", Language.Ukrainian),
                                                               new IsoLanguage("sk", "", Language.Slovak),
                                                               new IsoLanguage("th", "th", Language.Thai),
                                                               new IsoLanguage("pt", "br", Language.PortugueseBrazil),
                                                               new IsoLanguage("es", "mx", Language.SpanishLatino),
                                                               new IsoLanguage("ro", "", Language.Romanian),
                                                               new IsoLanguage("lv", "", Language.Latvian),
                                                               new IsoLanguage("fa", "", Language.Persian),
                                                               new IsoLanguage("ca", "", Language.Catalan),
                                                               new IsoLanguage("hr", "", Language.Croatian),
                                                               new IsoLanguage("sr", "", Language.Serbian),
                                                               new IsoLanguage("bs", "", Language.Bosnian),
                                                               new IsoLanguage("et", "", Language.Estonian),
                                                               new IsoLanguage("ta", "", Language.Tamil),
                                                               new IsoLanguage("id", "", Language.Indonesian),
                                                               new IsoLanguage("mk", "", Language.Macedonian),
                                                               new IsoLanguage("sl", "", Language.Slovenian),
                                                               new IsoLanguage("az", "", Language.Azerbaijani),
                                                               new IsoLanguage("uz", "", Language.Uzbek),
                                                               new IsoLanguage("ms", "", Language.Malay),
                                                               new IsoLanguage("ur", "", Language.Urdu),
                                                               new IsoLanguage("rm", "", Language.Romansh),
                                                               new IsoLanguage("ka", "", Language.Georgian),
                                                               new IsoLanguage("ga", "", Language.Irish)
                                                           };

        public static IsoLanguage Get(Language language)
        {
            return All.FirstOrDefault(l => l.Language == language);
        }

        public static IsoLanguage FindByName(string name)
        {
            return All.FirstOrDefault(l => l.Language.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase));
        }
    }
}
