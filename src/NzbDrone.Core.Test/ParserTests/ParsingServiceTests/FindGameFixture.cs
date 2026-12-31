using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    // Release names returned by a real indexer on 2026-12-29, except in the tests marked "not measured"
    [TestFixture]
    public class FindGameFixture : DbTest<ParsingService, Game>
    {
        private const int Pc = 4000;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IGameRepository>(Mocker.Resolve<GameRepository>());
            Mocker.SetConstant<IGameService>(Mocker.Resolve<GameService>());

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.FindByKey(It.IsAny<string>()))
                  .Returns<string>(key => new Platform { Id = PlatformId(key), Key = key, Name = PlatformCatalog.GetByKey(key).Name });
        }

        private static int PlatformId(string key)
        {
            return PlatformCatalog.All.TakeWhile(p => p.Key != key).Count() + 1;
        }

        private Game GivenGame(string title, int year, params string[] platforms)
        {
            var game = Builder<Game>.CreateNew()
                .With(g => g.Id = 0)
                .With(g => g.IgdbId = AllStoredModels.Count + 1)
                .With(g => g.Title = title)
                .With(g => g.CleanTitle = title.CleanGameTitle())
                .With(g => g.Year = year)
                .With(g => g.Ports = platforms.Select(p => new Port { PlatformId = PlatformId(p) }).ToList())
                .BuildNew();

            return Storage.Insert(game);
        }

        private Game GivenGameWithAnotherTitle(string title, string otherTitle, int year, params string[] platforms)
        {
            var game = GivenGame(title, year, platforms);

            game.AlternativeTitles = [new AlternativeTitle { Title = otherTitle, CleanTitle = otherTitle.CleanGameTitle() }];
            Storage.Update(game);

            return game;
        }

        private RemoteContent Map(string releaseTitle, SearchCriteriaBase searchCriteria = null)
        {
            return Subject.Map(GameReleaseParser.Parse(releaseTitle, [Pc]), searchCriteria);
        }

        private Game FindGame(string releaseTitle, SearchCriteriaBase searchCriteria = null)
        {
            var game = Map(releaseTitle, searchCriteria).Game;

            game.Should().NotBeNull();

            return game;
        }

        [TestCase("[SWITCH] Hollow.Knight (v1.4.3.2) [EUR - MULTI] XCI", "Hollow Knight")]
        [TestCase("[Switch] Hollow.Knight.Silksong.Base + Update.(V1.0.29354).[EU - MULTI] NSP-NoTAG", "Hollow Knight: Silksong")]
        [TestCase("[SWITCH] The.Legend.of.Zelda.Echoes.of Wisdom [EUR - MULTi] XCI -MBC", "The Legend of Zelda: Echoes of Wisdom")]
        [TestCase("[SWITCH] Pokemon.Violet.InclDlcs [EUR - MULTi] NSP -NOTAG", "Pokémon Violet")]
        [TestCase("[NGC] Super Smash Bros. Melee (v1.02) [US - EN] ISO", "Super Smash Bros. Melee")]
        [TestCase("[PS2]Asterix & Obelix XXL [EUR - MULTI].ISO", "Asterix and Obelix XXL")]
        [TestCase("Cinema Simulator 2027 (v1.5)-[FitGirl Repack]", "Cinema Simulator 2027")]
        public void should_ignore_case_accents_and_punctuation(string releaseTitle, string gameTitle)
        {
            GivenGame(gameTitle, 2001);

            FindGame(releaseTitle).Title.Should().Be(gameTitle);
        }

        [TestCase("Lost Soul Aside Deluxe Edition v1.103 [FitGirl Repack]", "Lost Soul Aside")]
        [TestCase("FINAL FANTASY RESONANCE: Digital Deluxe Edition (v1.0.1.0 + 3 DLCs)-[FitGirl Repack]", "Final Fantasy Resonance")]
        [TestCase("Dispatch: Complete Bundle (v1.0.19512 + 2 DLC/Bonuses)-[FitGirl Repack]", "Dispatch")]
        [TestCase("Songs of Silence: Complete Edition, v1.6.0-d.9224 + 10 DLCs/Bonuses [FitGirl Repack]", "Songs of Silence")]
        [TestCase("[PS2] Devil May Cry 3 - Dante's Awakening Special Edition [EU-MULTI] ISO", "Devil May Cry 3: Dante's Awakening")]
        [TestCase("[PS2] Dragon Ball Z - Budokai 3 - Edition Collector [EU-MULTI] ISO", "Dragon Ball Z: Budokai 3")]
        [TestCase("[PS2] Need For Speed Carbon Collector's Edition [EU-FR] ISO", "Need for Speed: Carbon")]
        [TestCase("[PS2] SSX.3 Platinum.v1.00 [EU MULTI] ISO", "SSX 3")]
        [TestCase("[PS2] Silent Hill 2 - Director's Cut [EU - MULTI] ISO", "Silent Hill 2")]
        [TestCase("Hollow Knight: Silksong & Soundtrack Bundle (v1.1.33339 + Bonus OST)-[FitGirl Repack]", "Hollow Knight: Silksong")]
        [TestCase("Hollow Knight: Silksong - Soundtrack Bundle Edition (v1.0.30000) [WIN X64 MULTI] [GOG]", "Hollow Knight: Silksong")]
        [TestCase("FINAL FANTASY TACTICS: The Ivalice Chronicles - Deluxe Edition & Soundtrack Bundle (v1.5.2 Denuvoless + 3 DLCs/Bonuses)-[FitGirl Repack]", "Final Fantasy Tactics: The Ivalice Chronicles")]
        [TestCase("Dark.Parables.Curse.of.Briar.Rose.EC.2016-[WIN FR] [PREACTIVATED]", "Dark Parables: Curse of Briar Rose")]
        [TestCase("First.Game.GOTY-GROUP", "First Game", Description = "Not measured")]
        [TestCase("First.Game.Game.of.the.Year.Edition-GROUP", "First Game", Description = "Not measured")]
        public void should_ignore_the_variant_of_the_release(string releaseTitle, string gameTitle)
        {
            GivenGame(gameTitle, 2016);

            FindGame(releaseTitle).Title.Should().Be(gameTitle);
        }

        [Test]
        public void should_ignore_the_variant_of_the_game()
        {
            GivenGame("The Legend of Zelda: Collector's Edition", 2003);
            GivenGame("The Legend of Zelda: The Wind Waker", 2002);

            FindGame("[NGC] The Legend Of Zelda [EU-MULTI] CISO").Title.Should().Be("The Legend of Zelda: Collector's Edition");
        }

        [Test]
        public void should_prefer_the_game_that_has_the_whole_title()
        {
            GivenGame("Ghost of Tsushima", 2020);
            GivenGame("Ghost of Tsushima: Director's Cut", 2021);

            FindGame("Ghost.of.Tsushima.DIRECTORS.CUT.v1053.9.1110.1020-RUNE").Title.Should().Be("Ghost of Tsushima: Director's Cut");
        }

        [TestCase("[Switch] Hollow.Knight.Silksong.Base + Update.(V1.0.29354).[EU - MULTI] NSP-NoTAG", "Hollow Knight")]
        [TestCase("[SWITCH] Hollow.Knight (v1.4.3.2) [EUR - MULTI] XCI", "Hollow Knight: Silksong")]
        [TestCase("[PS2] Final Fantasy X-2 [EU - MULTI] ISO", "Final Fantasy X", Description = "Not measured")]
        [TestCase("[PS2] Jak II : Hors la loi [EUR-MULTI] ISO", "Jak")]
        [TestCase("[Switch] Hades.II.v1.0 [EU-MULTi] NSP", "Hades", Description = "Not measured")]
        [TestCase("[Switch] Hades.v1.0 [EU-MULTi] NSP", "Hades II", Description = "Not measured")]
        [TestCase("[Switch] Hadean_Tactics_NSW-VENOM [EU-MULTi] NSP", "Hades")]
        [TestCase("FINAL.FANTASY.XV.POCKET.EDITION-RUNE", "Final Fantasy XV")]
        [TestCase("Final Fantasy VII Remake Intergrade (v.1.005) [LinuxRuleZ] [Linux MULTI PORTABLE] [PREACTIVATED]", "Final Fantasy VII")]
        [TestCase("[Switch] DUNGEONS & DRAGONS NEVERWINTER NIGHTS 2 ENHANCED EDITION v1.110 [US Multi] NSP", "Dungeons & Dragons: Neverwinter Nights 2")]
        public void should_not_take_a_sequel_or_a_remaster_for_the_game(string releaseTitle, string gameTitle)
        {
            GivenGame(gameTitle, 2001);

            Map(releaseTitle).Game.Should().BeNull();
        }

        [TestCase("Doom.2016-GROUP", 2016)]
        [TestCase("Doom.(1993)-GROUP", 1993)]
        [TestCase("Doom.Deluxe.Edition.2016-GROUP", 2016)]
        [TestCase("Doom.2016.Deluxe.Edition-GROUP", 2016)]
        public void should_tell_two_games_apart_by_their_year(string releaseTitle, int year)
        {
            // Not measured
            GivenGame("Doom", 1993, "pc");
            GivenGame("Doom", 2016, "pc");

            FindGame(releaseTitle).Year.Should().Be(year);
        }

        [Test]
        public void should_not_accept_a_game_of_another_year()
        {
            GivenGame("The Legend of Zelda: Echoes of Wisdom", 2023);

            Map("[SWITCH] The.Legend.Of.Zelda.Echoes.Of.Wisdom.2024.(V1.0.0).[EU-MULTI].NSP").Game.Should().BeNull();
        }

        [Test]
        public void should_prefer_the_game_that_has_a_port_on_the_platform()
        {
            GivenGame("Resident Evil 4", 2023, "pc", "ps5");
            var original = GivenGame("Resident Evil 4", 2005, "gamecube", "ps2");

            FindGame("[PS2] Resident Evil 4 [EU-MULTI] ISO").Id.Should().Be(original.Id);
        }

        [Test]
        public void should_report_ambiguous_games_when_the_platform_does_not_tell_them_apart()
        {
            GivenGame("Resident Evil 4", 2023, "pc");
            GivenGame("Resident Evil 4", 2005, "pc");

            var result = Map("Resident.Evil.4-GROUP");

            result.Game.Should().BeNull();
            result.GameMatchType.Should().Be(GameMatchType.Unknown);
            result.AmbiguousGames.Select(g => g.Year).Should().BeEquivalentTo([2023, 2005]);
        }

        [Test]
        public void should_choose_the_searched_game_among_ambiguous_games()
        {
            GivenGame("Resident Evil 4", 2023, "pc");
            var searched = GivenGame("Resident Evil 4", 2005, "pc");

            FindGame("Resident.Evil.4-GROUP", new PortSearchCriteria { Game = searched, Contents = [] }).Id.Should().Be(searched.Id);
        }

        [Test]
        public void should_not_choose_the_searched_game_when_only_the_other_one_has_the_port()
        {
            var searched = GivenGame("Resident Evil 4", 2023, "pc");
            var original = GivenGame("Resident Evil 4", 2005, "ps2");

            FindGame("[PS2] Resident Evil 4 [EU-MULTI] ISO", new PortSearchCriteria { Game = searched, Contents = [] }).Id.Should().Be(original.Id);
        }

        [Test]
        public void should_find_the_game_of_a_download_that_does_not_say_its_platform()
        {
            GivenGame("Supraland", 2019, "pc");

            var result = Subject.GetGameMatch("Supraland-PLAZA");

            result.Game.Title.Should().Be("Supraland");
            result.MatchType.Should().Be(GameMatchType.Title);
        }

        // The other titles are the ones IGDB gave on 2026-12-30
        [TestCase("[SWITCH] Paper.Mario.La.Porte.Millenaire [EUR - MULTi] NSP -NOTAG", "Paper Mario: The Thousand-Year Door", "Paper Mario : La Porte millénaire")]
        [TestCase("[PS2] Project Zero [EU - MULTI] ISO", "Fatal Frame", "Project Zero")]
        [TestCase("Hades 2 v1.137792 [MacOS Multi] [DRM FREE]", "Hades II", "Hades 2")]
        [TestCase("[Switch] Paper.Mario.La.Porte.Millenaire.Deluxe.Edition [EU] NSP", "Paper Mario: The Thousand-Year Door", "Paper Mario : La Porte millénaire", Description = "Not measured")]
        public void should_find_a_game_by_another_of_its_titles(string releaseTitle, string gameTitle, string otherTitle)
        {
            GivenGame("Hades", 2020);
            GivenGameWithAnotherTitle(gameTitle, otherTitle, 2001);

            var result = Map(releaseTitle);

            result.Game.Should().NotBeNull();
            result.Game.Title.Should().Be(gameTitle);
            result.GameMatchType.Should().Be(GameMatchType.Alias);
        }

        [TestCase("[PS2] Project Zero II - Crimson Butterfly [EU - MULTI] ISO")]
        [TestCase("[PS2] Project Zero 3 - The Tormented [EU - MULTI] ISO")]
        public void should_not_take_a_sequel_for_the_game_that_has_another_title(string releaseTitle)
        {
            GivenGameWithAnotherTitle("Fatal Frame", "Project Zero", 2001);

            Map(releaseTitle).Game.Should().BeNull();
        }

        // IGDB gives the title of the film, and "Chrono Trigger", to unlicensed games
        [TestCase("Final.Fantasy.VII.Advent.Children-GROUP", "Final Fantasy VII: Advent Children", "Final Fantasy VII")]
        [TestCase("[SNES] Chrono Trigger [US] SFC", "Chrono Trigger", "Chāoshí Kōng zhī Lún")]
        public void should_prefer_the_main_title_of_a_game_to_another_title_of_the_searched_game(string releaseTitle, string title, string searchedTitle)
        {
            // Not measured
            var searched = GivenGameWithAnotherTitle(searchedTitle, title, 1997, "pc", "snes");
            GivenGame(title, 2005, "ps1");

            FindGame(releaseTitle).Title.Should().Be(title);

            var result = Map(releaseTitle, new PortSearchCriteria { Game = searched, Contents = [] });

            result.Game.Should().NotBeNull();
            result.Game.Title.Should().Be(title);
            result.GameMatchType.Should().Be(GameMatchType.Title);
        }

        [Test]
        public void should_prefer_the_main_title_and_its_year_to_another_title()
        {
            // Not measured
            GivenGameWithAnotherTitle("Doom Eternal", "Doom 2016", 2020);
            GivenGame("Doom", 2016);

            FindGame("Doom.2016-GROUP").Title.Should().Be("Doom");
        }

        [TestCase("[SWITCH] Paper.Mario.La.Porte.Millenaire [EUR - MULTi] NSP -NOTAG", 2024)]
        [TestCase("[NGC] Paper.Mario.La.Porte.Millenaire [EU - FR] ISO", 2004, Description = "Not measured")]
        [TestCase("Paper.Mario.La.Porte.Millenaire.2004-GROUP", 2004, Description = "Not measured")]
        public void should_tell_a_remake_apart_when_it_shares_another_title(string releaseTitle, int year)
        {
            GivenGameWithAnotherTitle("Paper Mario: The Thousand-Year Door", "Paper Mario : La Porte millénaire", 2004, "gamecube");
            GivenGameWithAnotherTitle("Paper Mario: The Thousand-Year Door", "Paper Mario : La Porte millénaire", 2024, "switch");

            FindGame(releaseTitle).Year.Should().Be(year);
        }

        [Test]
        public void should_report_ambiguous_games_when_they_share_another_title()
        {
            GivenGameWithAnotherTitle("Paper Mario: The Thousand-Year Door", "Paper Mario : La Porte millénaire", 2004, "switch");
            var searched = GivenGameWithAnotherTitle("Paper Mario: The Thousand-Year Door", "Paper Mario : La Porte millénaire", 2024, "switch");
            const string releaseTitle = "[SWITCH] Paper.Mario.La.Porte.Millenaire [EUR - MULTi] NSP -NOTAG";

            var result = Map(releaseTitle);

            result.Game.Should().BeNull();
            result.GameMatchType.Should().Be(GameMatchType.Unknown);
            result.AmbiguousGames.Select(g => g.Year).Should().BeEquivalentTo([2004, 2024]);

            FindGame(releaseTitle, new PortSearchCriteria { Game = searched, Contents = [] }).Id.Should().Be(searched.Id);
        }

        [TestCase("")]
        [TestCase("[SWITCH]")]
        public void should_not_find_a_game_without_a_title(string title)
        {
            GivenGame("Supraland", 2019, "pc");

            Subject.GetGame(title).Should().BeNull();
        }
    }
}
