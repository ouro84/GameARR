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
                                          .With(e => e.ContentFileId = hasFile ? 1 : 0)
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
        public void should_monitor_the_base_game_of_every_port_for_all()
        {
            var platformZero = GivenContent(0, 1, false, DateTime.UtcNow.AddDays(-1));
            var aired = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var withFile = GivenContent(2, 1, true, DateTime.UtcNow.AddDays(-1));

            var monitoredPorts = Subject.SetMonitored(_game.Id, MonitorTypes.All);

            monitoredPorts.Should().BeEquivalentTo(new[] { 0, 1, 2 });

            var monitored = MonitoredByContentId();
            monitored[platformZero.Id].Should().BeTrue();
            monitored[aired.Id].Should().BeTrue();
            monitored[withFile.Id].Should().BeTrue();
        }

        [Test]
        public void should_unmonitor_everything_for_none()
        {
            var platformZero = GivenContent(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regular = GivenContent(1, 1, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_game.Id, MonitorTypes.None);

            var monitored = MonitoredByContentId();
            monitored[platformZero.Id].Should().BeFalse();
            monitored[regular.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_contents_without_files_for_missing()
        {
            var missing = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var existing = GivenContent(2, 1, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_game.Id, MonitorTypes.Missing);

            var monitored = MonitoredByContentId();
            monitored[missing.Id].Should().BeTrue();
            monitored[existing.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_contents_with_files_for_existing()
        {
            var missing = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var existing = GivenContent(2, 1, true, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_game.Id, MonitorTypes.Existing);

            var monitored = MonitoredByContentId();
            monitored[missing.Id].Should().BeFalse();
            monitored[existing.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_future_and_tba_contents_for_future()
        {
            var aired = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var future = GivenContent(2, 1, false, DateTime.UtcNow.AddDays(7));
            var tba = GivenContent(3, 1, false, null);

            Subject.SetMonitored(_game.Id, MonitorTypes.Future);

            var monitored = MonitoredByContentId();
            monitored[aired.Id].Should().BeFalse();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_contents_within_90_days_and_future_for_recent()
        {
            var old = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-200), monitored: true);
            var recent = GivenContent(2, 1, false, DateTime.UtcNow.AddDays(-5));
            var future = GivenContent(3, 1, false, DateTime.UtcNow.AddDays(30));
            var tba = GivenContent(4, 1, false, null);

            Subject.SetMonitored(_game.Id, MonitorTypes.Recent);

            var monitored = MonitoredByContentId();
            monitored[old.Id].Should().BeFalse();
            monitored[recent.Id].Should().BeTrue();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [TestCase(MonitorTypes.All)]
        [TestCase(MonitorTypes.Future)]
        [TestCase(MonitorTypes.Missing)]
        [TestCase(MonitorTypes.Recent)]
        public void should_only_monitor_the_base_game(MonitorTypes monitor)
        {
            var baseGame = GivenContent(1, Content.BaseGameNumber, false, DateTime.UtcNow.AddDays(1));
            var dlc = GivenContent(1, 2, false, DateTime.UtcNow.AddDays(1));
            var monitoredDlc = GivenContent(2, 2, false, DateTime.UtcNow.AddDays(1), monitored: true);

            Subject.SetMonitored(_game.Id, monitor).Should().Equal(1);

            var monitored = MonitoredByContentId();
            monitored[baseGame.Id].Should().BeTrue();
            monitored[dlc.Id].Should().BeFalse();
            monitored[monitoredDlc.Id].Should().BeFalse();
        }

        [Test]
        public void should_only_monitor_the_base_game_of_a_port_monitored_again()
        {
            var baseGame = GivenContent(1, Content.BaseGameNumber, false, DateTime.UtcNow);
            var dlc = GivenContent(1, 2, false, DateTime.UtcNow);
            var monitoredDlc = GivenContent(1, 3, false, DateTime.UtcNow, monitored: true);
            var otherPort = GivenContent(2, Content.BaseGameNumber, false, DateTime.UtcNow);

            Subject.SetMonitoredByPort(_game.Id, 1, true);

            var monitored = MonitoredByContentId();
            monitored[baseGame.Id].Should().BeTrue();
            monitored[dlc.Id].Should().BeFalse();
            monitored[monitoredDlc.Id].Should().BeTrue();
            monitored[otherPort.Id].Should().BeFalse();
        }

        [Test]
        public void should_unmonitor_every_content_of_an_unmonitored_port()
        {
            var baseGame = GivenContent(1, Content.BaseGameNumber, false, DateTime.UtcNow, monitored: true);
            var dlc = GivenContent(1, 2, false, DateTime.UtcNow, monitored: true);

            Subject.SetMonitoredByPort(_game.Id, 1, false);

            var monitored = MonitoredByContentId();
            monitored[baseGame.Id].Should().BeFalse();
            monitored[dlc.Id].Should().BeFalse();
        }

        [TestCase(MonitorTypes.Unknown)]
        [TestCase(MonitorTypes.Skip)]
        public void should_not_change_contents_when_there_is_nothing_to_apply(MonitorTypes monitor)
        {
            var unmonitored = GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var monitoredContent = GivenContent(2, 1, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            var monitoredPorts = Subject.SetMonitored(_game.Id, monitor);

            monitoredPorts.Should().BeEquivalentTo(new[] { 2 });

            var monitored = MonitoredByContentId();
            monitored[unmonitored.Id].Should().BeFalse();
            monitored[monitoredContent.Id].Should().BeTrue();
        }

        [Test]
        public void should_return_distinct_platform_ids_with_monitored_contents()
        {
            GivenContent(1, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenContent(1, 2, true, DateTime.UtcNow.AddDays(-1));
            GivenContent(2, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenContent(3, 1, true, DateTime.UtcNow.AddDays(-1));

            var monitoredPorts = Subject.SetMonitored(_game.Id, MonitorTypes.Missing);

            monitoredPorts.Should().BeEquivalentTo(new[] { 1, 2 });
        }
    }
}
