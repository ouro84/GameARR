using System.Globalization;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class LanguageParserFixture : CoreTest
    {
        // Release names returned by a real indexer on 2026-12-29
        [TestCase("[PS2] Final Fantasy XII [EU-FR] ISO", "French")]
        [TestCase("[PS2] Need For Speed Carbon Collector's Edition [EU-FR] ISO", "French")]
        [TestCase("[PS2]Le.Seigneur.des.anneaux.Le.Tiers-Âge [EU - FR] ISO", "French")]
        [TestCase("[PSP] FIFA 14 v1.00 [US - FR] CSO", "French")]
        [TestCase("[Switch]Darksiders.Warmastered.Edition.V1.0.0[EUR-FR]-XCi", "French")]
        [TestCase("Bridge.To.Another.World.La.Malediction.de.L.Hiver.EC.(v1.0)-[WIN FR] [PREACTIVATED]", "French")]
        [TestCase("[PS1]Final.Fantasy.Tactics.1997.[ENG].BIN", "English")]
        [TestCase("[Switch] KEMCO_RPG_Selection_Vol.13_NSW-HR [JAP-MULTi] XCI", "Japanese")]
        [TestCase("[SWITCH] Paper.Mario.La.Porte.Millenaire [EUR - MULTi] NSP -NOTAG", "Unknown")]
        [TestCase("[PS2] Dragon Ball Z - Budokai Tenkaichi 3 [EU-MULTI] ISO", "Unknown")]
        [TestCase("Supraland-PLAZA", "Unknown")]
        public void should_read_the_language_of_a_real_release(string title, string language)
        {
            ShouldRead(title, language);
        }

        // Not measured: the sample holds no release in these languages
        [TestCase("First.Game.English-GROUP", "English")]
        [TestCase("First.Game.Ing-GROUP", "English")]
        [TestCase("First.Game.French-GROUP", "French")]
        [TestCase("First.Game.TRUEFRENCH-GROUP", "French")]
        [TestCase("First.Game.VF-GROUP", "French")]
        [TestCase("First.Game.VF2-GROUP", "French")]
        [TestCase("First.Game.VFF-GROUP", "French")]
        [TestCase("First.Game.VFI-GROUP", "French")]
        [TestCase("First.Game.VFQ-GROUP", "French")]
        [TestCase("First_Game_FRA_GROUP", "French")]
        [TestCase("First.Game.Fre-GROUP", "French")]
        [TestCase("First.Game.Spanish-GROUP", "Spanish")]
        [TestCase("First Game [Castellano]", "Spanish")]
        [TestCase("First Game [Español]", "Spanish")]
        [TestCase("First.Game.Esp-GROUP", "Spanish")]
        [TestCase("First.Game.Spa-GROUP", "Spanish")]
        [TestCase("First.Game.Latino-GROUP", "Spanish (Latino)")]
        [TestCase("First.Game.German-GROUP", "German")]
        [TestCase("First.Game.SwissGerman-GROUP", "German")]
        [TestCase("First.Game.Ger-GROUP", "German")]
        [TestCase("First.Game.Ger.Dub-GROUP", "German")]
        [TestCase("First.Game.DE-GROUP", "German")]
        [TestCase("First Game - by Videomann", "German")]
        [TestCase("First.Game.Italian-GROUP", "Italian")]
        [TestCase("First.Game.ita-GROUP", "Italian")]
        [TestCase("First.Game.Danish-GROUP", "Danish")]
        [TestCase("First.Game.Dutch-GROUP", "Dutch")]
        [TestCase("First.Game.FLEMISH-GROUP", "Flemish")]
        [TestCase("First.Game.Japanese-GROUP", "Japanese")]
        [TestCase("First Game (JA)", "Japanese")]
        [TestCase("First.Game.JPN-GROUP", "Japanese")]
        [TestCase("First.Game.Icelandic-GROUP", "Icelandic")]
        [TestCase("First.Game.Chinese-GROUP", "Chinese")]
        [TestCase("First.Game.Cantonese-GROUP", "Chinese")]
        [TestCase("First.Game.Mandarin-GROUP", "Chinese")]
        [TestCase("First Game [CHS]", "Chinese")]
        [TestCase("First Game [CHT]", "Chinese")]
        [TestCase("First Game [BIG5]", "Chinese")]
        [TestCase("First Game [GB]", "Chinese")]
        [TestCase("First Game [繁中]", "Chinese")]
        [TestCase("First Game [简体]", "Chinese")]
        [TestCase("First.Game.国语音轨.GROUP", "Chinese")]
        [TestCase("First.Game.Korean-GROUP", "Korean")]
        [TestCase("First.Game.Russian-GROUP", "Russian")]
        [TestCase("First.Game.Rus-GROUP", "Russian")]
        [TestCase("First.Game.RU-GROUP", "Russian")]
        [TestCase("First.Game.Polish-GROUP", "Polish")]
        [TestCase("First.Game.PL-GROUP", "Polish")]
        [TestCase("First.Game.PLDUB-GROUP", "Polish")]
        [TestCase("First.Game.DUB-PL-GROUP", "Polish")]
        [TestCase("First.Game.LEKPL-GROUP", "Polish")]
        [TestCase("First.Game.PL-LEK-GROUP", "Polish")]
        [TestCase("First.Game.Vietnamese-GROUP", "Vietnamese")]
        [TestCase("First.Game.Swedish-GROUP", "Swedish")]
        [TestCase("First.Game.Norwegian-GROUP", "Norwegian")]
        [TestCase("First.Game.Finnish-GROUP", "Finnish")]
        [TestCase("First.Game.Turkish-GROUP", "Turkish")]
        [TestCase("First.Game.Tur-GROUP", "Turkish")]
        [TestCase("First.Game.Portuguese-GROUP", "Portuguese")]
        [TestCase("First.Game.Por.GROUP", "Portuguese")]
        [TestCase("First.Game.Brazilian-GROUP", "Portuguese (Brazil)")]
        [TestCase("First.Game.Dublado-GROUP", "Portuguese (Brazil)")]
        [TestCase("First.Game.Greek-GROUP", "Greek")]
        [TestCase("First.Game.Hungarian-GROUP", "Hungarian")]
        [TestCase("First.Game.HUN-GROUP", "Hungarian")]
        [TestCase("First.Game.HUNDUB-GROUP", "Hungarian")]
        [TestCase("First.Game.Hebrew-GROUP", "Hebrew")]
        [TestCase("First.Game.HebDub-GROUP", "Hebrew")]
        [TestCase("First.Game.LT-GROUP", "Lithuanian")]
        [TestCase("First.Game.CZ-GROUP", "Czech")]
        [TestCase("First.Game.ARABIC-GROUP", "Arabic")]
        [TestCase("First.Game.Hindi-GROUP", "Hindi")]
        [TestCase("First.Game.Bulgarian-GROUP", "Bulgarian")]
        [TestCase("First.Game.BGAUDIO-GROUP", "Bulgarian")]
        [TestCase("First.Game.BG-GROUP", "Bulgarian")]
        [TestCase("First.Game.Malayalam-GROUP", "Malayalam")]
        [TestCase("First.Game.Ukrainian-GROUP", "Ukrainian")]
        [TestCase("First Game 2xUkr", "Ukrainian")]
        [TestCase("First.Game.Slovak-GROUP", "Slovak")]
        [TestCase("First.Game.SK-GROUP", "Slovak")]
        [TestCase("First.Game.THAI-GROUP", "Thai")]
        [TestCase("First.Game.ROMANIAN-GROUP", "Romanian")]
        [TestCase("First.Game.RoDubbed-GROUP", "Romanian")]
        [TestCase("First.Game.Latvian-GROUP", "Latvian")]
        [TestCase("First.Game.LAV-GROUP", "Latvian")]
        [TestCase("First.Game.LV-GROUP", "Latvian")]
        [TestCase("First.Game.Catalan-GROUP", "Catalan")]
        [TestCase("First Game [Catalán]", "Catalan")]
        [TestCase("First.Game.Azerbaijani-GROUP", "Azerbaijani")]
        [TestCase("First.Game.Uzbek-GROUP", "Uzbek")]
        [TestCase("First.Game.Urdu-GROUP", "Urdu")]
        [TestCase("First.Game.Romansh-GROUP", "Romansh")]
        [TestCase("First.Game.Rumantsch-GROUP", "Romansh")]
        [TestCase("First.Game.Romansch-GROUP", "Romansh")]
        [TestCase("First.Game.Georgian-GROUP", "Georgian")]
        [TestCase("First.Game.Geo-GROUP", "Georgian")]
        [TestCase("First.Game.KA-GROUP", "Georgian")]
        [TestCase("First.Game.Irish-GROUP", "Irish")]
        [TestCase("First.Game.Gaeilge-GROUP", "Irish")]
        [TestCase("First.Game.Original-GROUP", "Original")]
        [TestCase("First.Game.Orig-GROUP", "Original")]
        public void should_read_a_language(string title, string language)
        {
            ShouldRead(title, language);
        }

        // Not measured
        [TestCase("First Game [ENG-FRE-ITA]", "English", "French", "Italian")]
        [TestCase("First Game Eng Fre Ger Ita Por Spa GROUP", "English", "French", "German", "Italian", "Portuguese", "Spanish")]
        [TestCase("First.Game.RU-KA-GROUP", "Russian", "Georgian")]
        [TestCase("First Game [Hindi+English]", "Hindi", "English")]
        [TestCase("First Game 2xUkr/Eng", "Ukrainian", "English")]
        public void should_read_several_languages(string title, params string[] languages)
        {
            ShouldRead(title, languages);
        }

        // Not measured
        [TestCase("First.Game.SUBFRENCH-GROUP")]
        [TestCase("First.Game.Ger.Eng.Sub-GROUP")]
        [TestCase("First Game [Eng-Subs]")]
        public void should_not_take_the_language_of_the_subtitles_for_the_one_of_the_game(string title)
        {
            ShouldRead(title, "Unknown");
        }

        // Not measured
        [TestCase("First.Game.German.DL-GROUP", "German", "Original")]
        [TestCase("First.Game.German.ML-GROUP", "German", "Original", "English")]
        [TestCase("First.Game.German.WEB-DL-GROUP", "German")]
        public void should_read_the_other_languages_of_a_german_release(string title, params string[] languages)
        {
            ShouldRead(title, languages);
        }

        [TestCase("First.Game.ICELANDIC-GROUP", "Icelandic")]
        [TestCase("First.Game.FINNISH-GROUP", "Finnish")]
        [TestCase("First.Game.VIETNAMESE-GROUP", "Vietnamese")]
        [TestCase("First.Game.Italian-GROUP", "Italian")]
        [TestCase("First.Game.Irish-GROUP", "Irish")]
        [TestCase("First.Game.FLEMISH-GROUP", "Flemish")]
        public void should_read_a_language_regardless_of_culture(string title, string language)
        {
            var current = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            try
            {
                ShouldRead(title, language);
            }
            finally
            {
                CultureInfo.CurrentCulture = current;
            }
        }

        private static void ShouldRead(string title, params string[] languages)
        {
            LanguageParser.ParseLanguages(title).Select(l => l.Name).Should().BeEquivalentTo(languages);
        }
    }
}
