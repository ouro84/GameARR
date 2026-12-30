using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Core.Test.MetadataSource.Igdb;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    // Reads Breath of the Wild from recorded IGDB answers: Wii U and Switch, each with the base game and two DLC.
    [TestFixture]
    public class RefreshContentServiceFixture : IgdbTest<RefreshContentService>
    {
        private const int Zelda = 7346;
        private const int MasterTrials = 41825;
        private const int ChampionsBallad = 41826;

        private Game _game;
        private List<Content> _remoteContents;

        // Stands in for the Contents table
        private List<Content> _storedContents;
        private List<Content> _insertedContents;
        private List<Content> _updatedContents;
        private List<Content> _deletedContents;

        [SetUp]
        public void Setup()
        {
            Igdb.AddEntries(ReadAllText("Files/Igdb/game-7346.json"));
            Igdb.AddEntries(ReadAllText("Files/Igdb/descendants-7346.json"));

            (_game, _remoteContents) = Mocker.Resolve<IgdbGameProvider>().GetGameInfo(Zelda);
            _game.Id = 1;
            _game.AddOptions = new AddGameOptions();

            _storedContents = new List<Content>();
            _insertedContents = new List<Content>();
            _updatedContents = new List<Content>();
            _deletedContents = new List<Content>();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(_game.Id))
                .Returns(() => _storedContents.ToList());

            Mocker.GetMock<IContentService>().Setup(c => c.InsertMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(contents =>
                {
                    _insertedContents = contents.ToList();
                    contents.ForEach(c => c.Id = _storedContents.Select(s => s.Id).DefaultIfEmpty().Max() + contents.IndexOf(c) + 1);
                    _storedContents.AddRange(contents);
                });

            Mocker.GetMock<IContentService>().Setup(c => c.UpdateMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(contents => _updatedContents = contents.ToList());

            Mocker.GetMock<IContentService>().Setup(c => c.DeleteMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(contents =>
                {
                    _deletedContents = contents.ToList();
                    contents.ForEach(c => _storedContents.Remove(c));
                });
        }

        private static int Switch => PlatformId("switch");
        private static int WiiU => PlatformId("wiiu");

        private void Refresh()
        {
            Subject.RefreshContentInfo(_game, _remoteContents.JsonClone());
        }

        private Content Remote(int platformId, int igdbId)
        {
            return _remoteContents.Single(c => c.PlatformId == platformId && c.IgdbId == igdbId);
        }

        private Content GivenNewDlc(int platformId, int igdbId, DateTime? releaseDate)
        {
            var dlc = Remote(Switch, Zelda).JsonClone();
            dlc.ContentNumber = 0;
            dlc.PlatformId = platformId;
            dlc.IgdbId = igdbId;
            dlc.ReleaseDate = releaseDate;
            _remoteContents.Add(dlc);

            return dlc;
        }

        private List<(int Number, int IgdbId)> Numbers(int platformId)
        {
            return _storedContents.Where(c => c.PlatformId == platformId)
                                  .OrderBy(c => c.ContentNumber)
                                  .Select(c => (c.ContentNumber, c.IgdbId))
                                  .ToList();
        }

        [Test]
        public void should_create_all_when_no_existing_contents()
        {
            Refresh();

            _insertedContents.Should().HaveCount(6);
            _updatedContents.Should().BeEmpty();
            _deletedContents.Should().BeEmpty();
        }

        [Test]
        public void should_number_the_base_game_first_then_the_dlc_by_release_date()
        {
            Remote(Switch, MasterTrials).ReleaseDate = Remote(Switch, ChampionsBallad).ReleaseDate.Value.AddDays(1);

            Refresh();

            Numbers(Switch).Should().Equal((1, Zelda), (2, ChampionsBallad), (3, MasterTrials));
            Numbers(WiiU).Should().Equal((1, Zelda), (2, MasterTrials), (3, ChampionsBallad));
        }

        [Test]
        public void should_number_the_dlc_without_a_release_date_last()
        {
            GivenNewDlc(Switch, 500, null);

            Refresh();

            Numbers(Switch).Should().Equal((1, Zelda), (2, MasterTrials), (3, ChampionsBallad), (4, 500));
        }

        [Test]
        public void should_give_the_next_number_to_a_dlc_released_between_two_others()
        {
            Refresh();

            GivenNewDlc(Switch, 500, Remote(Switch, MasterTrials).ReleaseDate.Value.AddDays(1));
            Refresh();

            Numbers(Switch).Should().Equal((1, Zelda), (2, MasterTrials), (3, ChampionsBallad), (4, 500));
            Numbers(WiiU).Should().Equal((1, Zelda), (2, MasterTrials), (3, ChampionsBallad));
            _updatedContents.Should().HaveCount(6);
        }

        [Test]
        public void should_keep_the_numbers_when_the_release_dates_change()
        {
            Refresh();

            Remote(Switch, ChampionsBallad).ReleaseDate = Remote(Switch, MasterTrials).ReleaseDate.Value.AddDays(-1);
            Refresh();

            Numbers(Switch).Should().Equal((1, Zelda), (2, MasterTrials), (3, ChampionsBallad));
        }

        [Test]
        public void should_keep_the_other_numbers_when_a_dlc_is_removed()
        {
            Refresh();

            _remoteContents.Remove(Remote(Switch, MasterTrials));
            Refresh();

            _deletedContents.Should().ContainSingle(c => c.PlatformId == Switch && c.IgdbId == MasterTrials);
            Numbers(Switch).Should().Equal((1, Zelda), (3, ChampionsBallad));

            GivenNewDlc(Switch, 500, new DateTime(2017, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            Refresh();

            Numbers(Switch).Should().Equal((1, Zelda), (3, ChampionsBallad), (4, 500));
        }

        [Test]
        public void should_not_reuse_the_number_of_a_dlc_removed_by_the_same_refresh()
        {
            Refresh();

            _remoteContents.Remove(Remote(Switch, ChampionsBallad));
            GivenNewDlc(Switch, 500, null);
            Refresh();

            Numbers(Switch).Should().Equal((1, Zelda), (2, MasterTrials), (4, 500));
        }

        [Test]
        public void should_number_the_contents_of_a_new_port_from_one()
        {
            var switchContents = _remoteContents.Where(c => c.PlatformId == Switch).ToList();
            _remoteContents.RemoveAll(switchContents.Contains);
            Refresh();

            _remoteContents.AddRange(switchContents);
            Refresh();

            _insertedContents.Should().HaveCount(3).And.OnlyContain(c => c.PlatformId == Switch);
            Numbers(Switch).Should().Equal((1, Zelda), (2, MasterTrials), (3, ChampionsBallad));
        }

        [Test]
        public void should_find_the_base_game_again_when_another_entry_brings_the_platform()
        {
            Refresh();
            var baseGameId = _storedContents.Single(c => c.PlatformId == Switch && c.IgdbId == Zelda).Id;

            Remote(Switch, Zelda).IgdbId = 600;
            Refresh();

            _insertedContents.Should().BeEmpty();
            _deletedContents.Should().BeEmpty();
            Numbers(Switch).First().Should().Be((1, 600));
            _storedContents.Single(c => c.IgdbId == 600).Id.Should().Be(baseGameId);
        }

        [Test]
        public void should_update_all_when_all_existing_contents()
        {
            Refresh();
            Refresh();

            _insertedContents.Should().BeEmpty();
            _updatedContents.Should().HaveCount(6);
            _deletedContents.Should().BeEmpty();
        }

        [Test]
        public void should_delete_all_when_all_existing_contents_are_gone_from_datasource()
        {
            Refresh();

            _remoteContents.Clear();
            Refresh();

            _insertedContents.Should().BeEmpty();
            _updatedContents.Should().BeEmpty();
            _deletedContents.Should().HaveCount(6);
        }

        [Test]
        public void should_delete_duplicated_contents()
        {
            Refresh();

            var duplicates = _storedContents.Take(2).ToList().JsonClone();
            _storedContents.AddRange(duplicates);
            Refresh();

            _insertedContents.Should().BeEmpty();
            _updatedContents.Should().HaveCount(6);
            _deletedContents.Should().HaveCount(2);
        }

        [Test]
        public void should_remove_duplicate_remote_contents_before_processing()
        {
            _remoteContents.AddRange(_remoteContents.Take(2).ToList().JsonClone());

            Refresh();

            _insertedContents.Should().HaveCount(6);
        }

        [Test]
        public void should_not_change_monitored_status_for_existing_contents()
        {
            Refresh();
            _storedContents.ForEach(c => c.Monitored = true);

            _game.Ports.ForEach(p => p.Monitored = false);
            Refresh();

            _updatedContents.Should().HaveCount(6);
            _updatedContents.Should().OnlyContain(c => c.Monitored);
        }

        [Test]
        public void should_monitor_a_new_content_only_if_its_port_is_monitored()
        {
            _game.Ports.Single(p => p.PlatformId == WiiU).Monitored = false;

            Refresh();

            _insertedContents.Where(c => c.PlatformId == Switch).Should().HaveCount(3).And.OnlyContain(c => c.Monitored);
            _insertedContents.Where(c => c.PlatformId == WiiU).Should().HaveCount(3).And.OnlyContain(c => !c.Monitored);
        }

        [Test]
        public void should_unmonitor_the_released_contents_of_a_game_that_had_none()
        {
            _game.AddOptions = null;

            Refresh();

            _insertedContents.Should().OnlyContain(c => !c.Monitored);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_old_contents_monitored_if_the_game_already_had_contents()
        {
            var dlc = _remoteContents.Where(c => c.IgdbId != Zelda).ToList();
            _remoteContents.RemoveAll(dlc.Contains);
            Refresh();

            _game.AddOptions = null;
            _remoteContents.AddRange(dlc);
            Refresh();

            _insertedContents.Should().HaveCount(4).And.OnlyContain(c => c.Monitored);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_override_empty_release_dates_of_an_ended_game()
        {
            _game.Status = GameStatusType.Ended;
            _game.FirstAired = new DateTime(2017, 3, 3, 0, 0, 0, DateTimeKind.Utc);
            _remoteContents.ForEach(c => c.ReleaseDate = null);

            Refresh();

            _insertedContents.Should().HaveCount(6).And.OnlyContain(c => c.ReleaseDate == _game.FirstAired);
        }

        [Test]
        public void should_use_tba_for_content_title_when_null()
        {
            Remote(Switch, MasterTrials).Title = null;

            Refresh();

            _insertedContents.Single(c => c.PlatformId == Switch && c.IgdbId == MasterTrials).Title.Should().Be("TBA");
        }

        [Test]
        public void should_update_release_date_when_multiple_contents_are_released_on_the_same_day()
        {
            var releaseDate = new DateTime(2017, 6, 30, 0, 0, 0, DateTimeKind.Utc);
            _game.Runtime = 30;
            _remoteContents.RemoveAll(c => c.PlatformId != Switch);
            _remoteContents.ForEach(c => c.ReleaseDate = releaseDate);

            Refresh();

            _insertedContents.OrderBy(c => c.ContentNumber).Select(c => c.ReleaseDate)
                .Should().Equal(releaseDate, releaseDate.AddMinutes(30), releaseDate.AddMinutes(60));
        }

        [Test]
        public void should_not_update_release_date_when_more_than_three_contents_are_released_on_the_same_day()
        {
            var releaseDate = new DateTime(2017, 6, 30, 0, 0, 0, DateTimeKind.Utc);
            _game.Runtime = 30;
            GivenNewDlc(Switch, 500, releaseDate);
            _remoteContents.RemoveAll(c => c.PlatformId != Switch);
            _remoteContents.ForEach(c => c.ReleaseDate = releaseDate);

            Refresh();

            _insertedContents.Should().HaveCount(4).And.OnlyContain(c => c.ReleaseDate == releaseDate);
        }
    }
}
