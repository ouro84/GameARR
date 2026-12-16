using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentRepositoryTests
{
    [TestFixture]
    public class SetContentMonitoredByGameFixture : DbTest<ContentRepository, Content>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Id = 0)
                                     .With(s => s.Runtime = 30)
                                     .With(s => s.Monitored = true)
                                     .Build();

            _game.Id = Db.Insert(_game).Id;
        }

        private Content GivenContent(int platformId, int contentNumber, bool hasFile, DateTime? airDateUtc, bool monitored = false)
        {
            var content = Builder<Content>.CreateNew()
                                          .With(e => e.Id = 0)
                                          .With(e => e.GameId = _game.Id)
                                          .With(e => e.PlatformId = platformId)
                                          .With(e => e.ContentNumber = contentNumber)
                                          .With(e => e.EpisodeFileId = hasFile ? 1 : 0)
                                          .With(e => e.ReleaseDate = airDateUtc)
                                          .With(e => e.Monitored = monitored)
                                          .Build();

            return Db.Insert(content);
        }

        private Dictionary<int, bool> MonitoredByContentId()
        {
            return Subject.GetContents(_game.Id).ToDictionary(e => e.Id, e => e.Monitored);
        }

        [Test]
        public void should_monitor_all_regular_episodes_and_unmonitor_specials_for_all()
        {
            var special = GivenContent(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var aired = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var withFile = GivenContent(2, 1, true, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_game.Id, MonitorTypes.All, 1, 2);

            var monitored = MonitoredByContentId();
            monitored[special.Id].Should().BeFalse();
            monitored[aired.Id].Should().BeTrue();
            monitored[withFile.Id].Should().BeTrue();
        }

        [Test]
        public void should_unmonitor_everything_for_none()
        {
            var special = GivenContent(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regular = GivenContent(1, 1, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_game.Id, MonitorTypes.None, 1, 2);

            var monitored = MonitoredByContentId();
            monitored[special.Id].Should().BeFalse();
            monitored[regular.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_contents_without_files_for_missing()
        {
            var missing = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var existing = GivenContent(1, 2, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_game.Id, MonitorTypes.Missing, 1, 1);

            var monitored = MonitoredByContentId();
            monitored[missing.Id].Should().BeTrue();
            monitored[existing.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_contents_with_files_for_existing()
        {
            var missing = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var existing = GivenContent(1, 2, true, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_game.Id, MonitorTypes.Existing, 1, 1);

            var monitored = MonitoredByContentId();
            monitored[missing.Id].Should().BeFalse();
            monitored[existing.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_future_and_tba_contents_for_future()
        {
            var aired = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var future = GivenContent(1, 2, false, DateTime.UtcNow.AddDays(7));
            var tba = GivenContent(1, 3, false, null);

            Subject.SetMonitored(_game.Id, MonitorTypes.Future, 1, 1);

            var monitored = MonitoredByContentId();
            monitored[aired.Id].Should().BeFalse();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_contents_within_90_days_and_future_for_recent()
        {
            var old = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-200), monitored: true);
            var recent = GivenContent(1, 2, false, DateTime.UtcNow.AddDays(-5));
            var future = GivenContent(1, 3, false, DateTime.UtcNow.AddDays(30));
            var tba = GivenContent(1, 4, false, null);

            Subject.SetMonitored(_game.Id, MonitorTypes.Recent, 1, 1);

            var monitored = MonitoredByContentId();
            monitored[old.Id].Should().BeFalse();
            monitored[recent.Id].Should().BeTrue();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_only_pilot_for_pilot()
        {
            var pilot = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var other = GivenContent(1, 2, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var laterPort = GivenContent(2, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_game.Id, MonitorTypes.Pilot, 1, 2);

            var monitored = MonitoredByContentId();
            monitored[pilot.Id].Should().BeTrue();
            monitored[other.Id].Should().BeFalse();
            monitored[laterPort.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_first_season_for_first_season()
        {
            var firstSeason = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var secondPort = GivenContent(2, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_game.Id, MonitorTypes.FirstSeason, 1, 2);

            var monitored = MonitoredByContentId();
            monitored[firstSeason.Id].Should().BeTrue();
            monitored[secondPort.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_last_season_for_last_season()
        {
            var firstSeason = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var lastSeason = GivenContent(2, 1, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_game.Id, MonitorTypes.LastSeason, 1, 2);

            var monitored = MonitoredByContentId();
            monitored[firstSeason.Id].Should().BeFalse();
            monitored[lastSeason.Id].Should().BeTrue();
        }

        [Test]
        public void should_only_change_specials_for_monitor_specials()
        {
            var special = GivenContent(0, 1, false, DateTime.UtcNow.AddDays(-1));
            var regularMonitored = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularUnmonitored = GivenContent(1, 2, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_game.Id, MonitorTypes.MonitorSpecials, 1, 1);

            var monitored = MonitoredByContentId();
            monitored[special.Id].Should().BeTrue();

            monitored[regularMonitored.Id].Should().BeTrue();
            monitored[regularUnmonitored.Id].Should().BeFalse();
        }

        [Test]
        public void should_only_change_specials_for_unmonitor_specials()
        {
            var special = GivenContent(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularMonitored = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularUnmonitored = GivenContent(1, 2, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_game.Id, MonitorTypes.UnmonitorSpecials, 1, 1);

            var monitored = MonitoredByContentId();
            monitored[special.Id].Should().BeFalse();

            monitored[regularMonitored.Id].Should().BeTrue();
            monitored[regularUnmonitored.Id].Should().BeFalse();
        }

        [Test]
        public void should_return_distinct_platform_ids_with_monitored_contents()
        {
            GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenContent(1, 2, true, DateTime.UtcNow.AddDays(-1));
            GivenContent(2, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenContent(3, 1, true, DateTime.UtcNow.AddDays(-1));

            var monitoredPorts = Subject.SetMonitored(_game.Id, MonitorTypes.Missing, 1, 3);

            monitoredPorts.Should().BeEquivalentTo(new[] { 1, 2 });
        }
    }
}
