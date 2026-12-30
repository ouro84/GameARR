using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Igdb
{
    // The entries are real IGDB answers recorded on 2026-12-30.
    [TestFixture]
    public class IgdbGameProviderFixture : IgdbTest<IgdbGameProvider>
    {
        private const int ChronoTrigger = 1802;
        private const int ChronoTriggerPs1 = 263446;
        private const int ChronoTriggerDs = 20398;
        private const int ChronoTriggerPc = 206320;
        private const int ChronoTriggerMod = 439261;
        private const int Zelda = 7346;
        private const int ZeldaSwitch2 = 338072;
        private const int MasterTrials = 41825;
        private const int ChampionsBallad = 41826;

        [SetUp]
        public void Setup()
        {
            Igdb.AddEntries(ReadAllText("Files/Igdb/game-1802.json"));
            Igdb.AddEntries(ReadAllText("Files/Igdb/descendants-1802.json"));
            Igdb.AddEntries(ReadAllText("Files/Igdb/game-7346.json"));
            Igdb.AddEntries(ReadAllText("Files/Igdb/descendants-7346.json"));
            Igdb.SetSearchResults(ReadAllText("Files/Igdb/search-chrono-trigger.json"));
        }

        private void GivenCopy(int id, int copyId, Action<JObject> change)
        {
            var copy = (JObject)Igdb.Entry(id).DeepClone();
            copy["id"] = copyId;
            change(copy);
            Igdb.AddEntries(new JArray(copy).ToString());
        }

        private static JArray Platforms(params int[] ids)
        {
            return new JArray(ids.Select(id => new JObject { ["id"] = id }));
        }

        private static List<string> PortTitles(Game game)
        {
            return game.Ports.Select(p => p.Title).ToList();
        }

        private static Content BaseGame(IEnumerable<Content> contents, string platformKey)
        {
            return contents.Single(c => c.PlatformId == PlatformId(platformKey) && c.ContentNumber == 0);
        }

        [Test]
        public void should_put_the_exact_title_with_the_most_ratings_first()
        {
            var games = Subject.SearchForNewGame("Chrono Trigger");

            games.Select(g => g.IgdbId).Should().Equal(ChronoTrigger, ChronoTriggerPc, 281408, 263448);
        }

        [Test]
        public void should_ignore_case_and_punctuation_when_matching_the_title()
        {
            Subject.SearchForNewGame("chrono-trigger").First().IgdbId.Should().Be(ChronoTrigger);
        }

        [Test]
        public void should_replace_a_port_by_its_game()
        {
            Igdb.KeepSearchResults(ChronoTriggerDs);

            var game = Subject.SearchForNewGame("Chrono Trigger DS").Should().ContainSingle().Subject;

            game.IgdbId.Should().Be(ChronoTrigger);
            PortTitles(game).Should().BeEquivalentTo("SNES", "Wii", "PS1", "PS3", "PSP", "DS");
        }

        [Test]
        public void should_rank_a_game_by_the_title_of_its_port()
        {
            Igdb.KeepSearchResults(ChronoTriggerPc, ChronoTriggerDs);
            Igdb.Entry(ChronoTriggerPc)["name"] = "Something else";
            Igdb.Entry(ChronoTriggerPc)["total_rating_count"] = 5000;
            Igdb.Entry(ChronoTriggerDs)["name"] = "Chrono Trigger DS";

            Subject.SearchForNewGame("Chrono Trigger DS").Select(g => g.IgdbId).Should().Equal(ChronoTrigger, ChronoTriggerPc);
        }

        [Test]
        public void should_leave_out_mods()
        {
            Igdb.AddSearchResult(ChronoTriggerMod);

            Subject.SearchForNewGame("Chrono Trigger").Should().NotContain(g => g.IgdbId == ChronoTriggerMod);
        }

        [Test]
        public void should_leave_out_editions()
        {
            Igdb.Entry(ChronoTriggerPc)["version_parent"] = ChronoTrigger;

            Subject.SearchForNewGame("Chrono Trigger").Should().NotContain(g => g.IgdbId == ChronoTriggerPc);
        }

        [Test]
        public void should_leave_out_a_game_without_any_supported_platform()
        {
            // Satellaview only
            Subject.SearchForNewGame("Chrono Trigger").Should().NotContain(g => g.IgdbId == 79447);
        }

        [Test]
        public void should_escape_the_title()
        {
            Subject.SearchForNewGame("Say \"Chrono\" \\ Trigger");

            Igdb.Queries.First().Should().Contain("search \"Say \\\"Chrono\\\" \\\\ Trigger\";");
        }

        [TestCase(null)]
        [TestCase("  ")]
        public void should_not_search_a_blank_title(string title)
        {
            Subject.SearchForNewGame(title).Should().BeEmpty();

            Igdb.GameRequests.Should().BeEmpty();
        }

        [Test]
        public void should_not_loop_when_ports_are_each_other_parent()
        {
            Igdb.KeepSearchResults(ChronoTriggerDs);
            Igdb.Entry(ChronoTriggerPs1)["parent_game"] = ChronoTriggerDs;

            Subject.SearchForNewGame("Chrono Trigger").Should().BeEmpty();

            Igdb.GameRequests.Should().HaveCount(2);
        }

        [Test]
        public void should_not_ask_twice_for_a_missing_parent()
        {
            Igdb.KeepSearchResults(ChronoTriggerDs);
            Igdb.Entry(ChronoTriggerDs)["parent_game"] = 999999;

            Subject.SearchForNewGame("Chrono Trigger").Should().BeEmpty();

            Igdb.GameRequests.Should().HaveCount(2);
        }

        [Test]
        public void should_read_the_entry_of_a_game()
        {
            var game = Subject.GetGameInfo(Zelda).Item1;

            game.IgdbId.Should().Be(Zelda);
            game.Title.Should().Be("The Legend of Zelda: Breath of the Wild");
            game.CleanTitle.Should().Be("thelegendzeldabreathwild");
            game.SortTitle.Should().Be("legend of zelda breath of the wild");
            game.TitleSlug.Should().Be("the-legend-of-zelda-breath-of-the-wild");
            game.Overview.Should().StartWith("The Legend of Zelda: Breath of the Wild is the first 3D open-world game");
            game.Year.Should().Be(2017);
            game.Genres.Should().Equal("Puzzle", "Adventure");
            game.Network.Should().Be("Nintendo");
            game.Ratings.Value.Should().Be(9.5m);
            game.Ratings.Votes.Should().Be(3069);
            game.Status.Should().Be(GameStatusType.Continuing);
            game.Monitored.Should().BeTrue();
        }

        [Test]
        public void should_read_the_cover_and_one_artwork()
        {
            var game = Subject.GetGameInfo(Zelda).Item1;

            game.Images.Select(i => (i.CoverType, i.RemoteUrl)).Should().Equal(
                (MediaCoverTypes.Poster, "https://images.igdb.com/igdb/image/upload/t_cover_big_2x/co3p2d.jpg"),
                (MediaCoverTypes.Fanart, "https://images.igdb.com/igdb/image/upload/t_1080p/ak6iozckwj322sjmxqd4.jpg"));
        }

        [Test]
        public void should_accept_an_entry_with_only_a_name()
        {
            Igdb.AddEntries("[{\"id\": 1, \"name\": \"Bare\", \"game_type\": {\"id\": 0}}]");

            var (game, contents) = Subject.GetGameInfo(1);

            game.Title.Should().Be("Bare");
            game.Year.Should().Be(0);
            game.Images.Should().BeEmpty();
            game.Ports.Should().BeEmpty();
            game.Status.Should().Be(GameStatusType.Upcoming);
            contents.Should().BeEmpty();
        }

        [Test]
        public void should_gather_the_ports_of_every_entry_of_the_game()
        {
            var game = Subject.GetGameInfo(ChronoTrigger).Item1;

            // SNES and Wii come from the game, PS1, PS3 and PSP from 263446, DS from 20398.
            // The PC version is a remaster, hence another Game.
            PortTitles(game).Should().BeEquivalentTo("SNES", "Wii", "PS1", "PS3", "PSP", "DS");
            game.Ports.Select(p => p.PlatformId).Should().BeEquivalentTo(
                new[] { "snes", "wii", "ps1", "ps3", "psp", "ds" }.Select(PlatformId));
            game.Ports.Should().OnlyContain(p => p.Monitored);
        }

        [Test]
        public void should_date_the_base_game_with_the_oldest_release_on_each_platform()
        {
            var contents = Subject.GetGameInfo(ChronoTrigger).Item2;

            contents.Should().HaveCount(6);

            // The oldest SNES date is the Super Famicom one, a separate IGDB platform.
            BaseGame(contents, "snes").ReleaseDate.Should().Be(new DateTime(1995, 3, 11, 0, 0, 0, DateTimeKind.Utc));
            BaseGame(contents, "wii").ReleaseDate.Should().Be(new DateTime(2011, 4, 26, 0, 0, 0, DateTimeKind.Utc));
            BaseGame(contents, "ps1").ReleaseDate.Should().Be(new DateTime(1999, 11, 2, 0, 0, 0, DateTimeKind.Utc));
            BaseGame(contents, "ds").ReleaseDate.Should().Be(new DateTime(2008, 11, 20, 0, 0, 0, DateTimeKind.Utc));
        }

        [Test]
        public void should_link_the_base_game_to_the_entry_that_brings_the_platform()
        {
            var contents = Subject.GetGameInfo(ChronoTrigger).Item2;

            BaseGame(contents, "snes").IgdbId.Should().Be(ChronoTrigger);
            BaseGame(contents, "ps1").IgdbId.Should().Be(ChronoTriggerPs1);
            BaseGame(contents, "ds").IgdbId.Should().Be(ChronoTriggerDs);
        }

        [Test]
        public void should_add_the_dlc_to_the_platforms_they_exist_on()
        {
            var (game, contents) = Subject.GetGameInfo(Zelda);

            // Switch 2 is outside the v1
            PortTitles(game).Should().BeEquivalentTo("Wii U", "Switch");

            foreach (var platformId in new[] { PlatformId("wiiu"), PlatformId("switch") })
            {
                contents.Where(c => c.PlatformId == platformId).Select(c => (c.ContentNumber, c.IgdbId, c.Title)).Should().Equal(
                    (0, Zelda, "The Legend of Zelda: Breath of the Wild"),
                    (MasterTrials, MasterTrials, "The Legend of Zelda: Breath of the Wild - The Master Trials"),
                    (ChampionsBallad, ChampionsBallad, "The Legend of Zelda: Breath of the Wild - The Champions' Ballad"));
            }

            contents.Should().HaveCount(6);
            contents.First(c => c.IgdbId == ChampionsBallad).ReleaseDate.Should().Be(new DateTime(2017, 12, 7, 0, 0, 0, DateTimeKind.Utc));
        }

        [Test]
        public void should_leave_a_dlc_out_of_a_platform_it_does_not_exist_on()
        {
            Igdb.Entry(MasterTrials)["platforms"] = Platforms(130);

            var contents = Subject.GetGameInfo(Zelda).Item2;

            contents.Where(c => c.IgdbId == MasterTrials).Select(c => c.PlatformId).Should().Equal(PlatformId("switch"));
        }

        [Test]
        public void should_keep_content_numbers_when_igdb_adds_a_dlc()
        {
            var before = Subject.GetGameInfo(Zelda).Item2.Select(c => (c.PlatformId, c.ContentNumber, c.IgdbId)).ToList();

            GivenCopy(MasterTrials, 500, _ => { });
            GivenCopy(MasterTrials, 500000, _ => { });
            var after = Subject.GetGameInfo(Zelda).Item2;

            after.Should().HaveCount(10);
            after.Select(c => (c.PlatformId, c.ContentNumber, c.IgdbId)).Should().Contain(before);
            after.Select(c => (c.PlatformId, c.ContentNumber)).Should().OnlyHaveUniqueItems();
        }

        [Test]
        public void should_find_the_dlc_of_a_port()
        {
            Igdb.Entry(MasterTrials)["parent_game"] = ZeldaSwitch2;

            Subject.GetGameInfo(Zelda).Item2.Should().Contain(c => c.IgdbId == MasterTrials);
        }

        [Test]
        public void should_not_take_the_port_of_a_dlc_for_a_port_of_the_game()
        {
            Igdb.Entry(ZeldaSwitch2)["parent_game"] = MasterTrials;
            Igdb.Entry(ZeldaSwitch2)["platforms"] = Platforms(9);

            PortTitles(Subject.GetGameInfo(Zelda).Item1).Should().NotContain("PS3");
        }

        [Test]
        public void should_leave_out_the_editions_of_a_game()
        {
            Igdb.Entry(MasterTrials)["version_parent"] = Zelda;

            Subject.GetGameInfo(Zelda).Item2.Should().NotContain(c => c.IgdbId == MasterTrials);
        }

        [TestCase("YYYY")]
        [TestCase("TBD")]
        [TestCase("YYYYQ1")] // not measured, written from the IGDB documentation
        public void should_only_keep_a_full_date(string format)
        {
            foreach (var releaseDate in Igdb.Entry(MasterTrials)["release_dates"])
            {
                releaseDate["date_format"]["format"] = format;
            }

            Subject.GetGameInfo(Zelda).Item2.Where(c => c.IgdbId == MasterTrials)
                .Should()
                .HaveCount(2)
                .And.OnlyContain(c => c.ReleaseDate == null);
        }

        [Test]
        public void should_ignore_the_date_of_a_cancelled_release()
        {
            foreach (var releaseDate in Igdb.Entry(MasterTrials)["release_dates"])
            {
                releaseDate["status"] = new JObject { ["name"] = "Cancelled" };
            }

            Subject.GetGameInfo(Zelda).Item2.Where(c => c.IgdbId == MasterTrials).Should().OnlyContain(c => c.ReleaseDate == null);
        }

        [TestCase("Cancelled")]
        [TestCase("Delisted")]
        public void should_end_a_game_that_is_no_longer_sold(string status)
        {
            Igdb.Entry(Zelda)["game_status"] = new JObject { ["status"] = status };

            Subject.GetGameInfo(Zelda).Item1.Status.Should().Be(GameStatusType.Ended);
        }

        [Test]
        public void should_mark_a_future_game_as_upcoming()
        {
            Igdb.Entry(Zelda)["first_release_date"] = DateTimeOffset.UtcNow.AddDays(30).ToUnixTimeSeconds();

            Subject.GetGameInfo(Zelda).Item1.Status.Should().Be(GameStatusType.Upcoming);
        }

        [TestCase(999999)] // unknown to IGDB
        [TestCase(ChronoTriggerDs)]
        [TestCase(ChronoTriggerMod)]
        [TestCase(MasterTrials)]
        public void should_fail_when_the_identifier_is_not_a_game(int igdbId)
        {
            Subject.Invoking(s => s.GetGameInfo(igdbId)).Should().Throw<GameNotFoundException>().WithMessage($"*{igdbId}*");
        }

        [Test]
        public void should_read_a_game_that_is_its_own_descendant()
        {
            Igdb.Entry(ChronoTrigger)["parent_game"] = ChronoTriggerDs;
            Igdb.Entry(ChronoTrigger)["game_type"]["id"] = 0;

            var (game, contents) = Subject.GetGameInfo(ChronoTrigger);

            game.Ports.Should().HaveCount(6);
            contents.Should().HaveCount(6);
        }

        [Test]
        public void should_stop_after_a_few_levels()
        {
            for (var i = 0; i < 20; i++)
            {
                var parent = i == 0 ? Zelda : 900000 + i - 1;
                GivenCopy(ZeldaSwitch2, 900000 + i, e => e["parent_game"] = parent);
            }

            Subject.GetGameInfo(Zelda).Item1.IgdbId.Should().Be(Zelda);

            // The game, then five levels
            Igdb.GameRequests.Should().HaveCount(6);
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
