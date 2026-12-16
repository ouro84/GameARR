using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentMonitoredServiceTests
{
    [TestFixture]
    public class SetContentMontitoredFixture : CoreTest<ContentMonitoredService>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Status = GameStatusType.Continuing)
                                     .With(s => s.Ports = new List<Port>
                                                            {
                                                                new Port { PlatformId = 0, Monitored = true },
                                                                new Port { PlatformId = 1, Monitored = true },
                                                                new Port { PlatformId = 2, Monitored = true }
                                                            })
                                     .Build();

            GivenMonitoredPorts(_game.Ports.Where(s => s.PlatformId > 0 && s.Monitored)
                                                 .Select(s => s.PlatformId)
                                                 .ToArray());
        }

        private void GivenMonitoredPorts(params int[] platformIds)
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.SetContentMonitoredByGame(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(platformIds.ToList());
        }

        [Test]
        public void should_update_game_without_changing_contents_when_options_are_null()
        {
            Subject.SetContentMonitoredStatus(_game, null);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByGame(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_do_nothing_when_skip()
        {
            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Skip });

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByGame(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_apply_monitored_status_with_first_and_last_season()
        {
            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByGame(_game.Id, MonitorTypes.Missing, 1, 2), Times.Once());
        }

        [Test]
        public void should_monitor_last_season_when_monitoring_all()
        {
            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.All });

            VerifyPortMonitored(2);
        }

        [Test]
        public void should_monitor_last_season_when_monitoring_future_and_series_continuing()
        {
            _game.Status = GameStatusType.Continuing;

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyPortMonitored(2);
        }

        [Test]
        public void should_monitor_last_season_when_monitoring_future_and_series_upcoming()
        {
            _game.Status = GameStatusType.Upcoming;

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyPortMonitored(2);
        }

        [Test]
        public void should_not_monitor_last_season_when_monitoring_future_and_series_ended()
        {
            _game.Status = GameStatusType.Ended;

            GivenMonitoredPorts();

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyPortNotMonitored(2);
        }

        [Test]
        public void should_not_monitor_first_season_when_monitoring_pilot()
        {
            GivenMonitoredPorts(1);

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Pilot });

            VerifyPortNotMonitored(1);
        }

        [Test]
        public void should_monitor_port_with_monitored_contents()
        {
            GivenMonitoredPorts(1);

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            VerifyPortMonitored(1);
            VerifyPortNotMonitored(2);
        }

        [Test]
        public void should_unmonitor_ports_without_monitored_contents()
        {
            GivenMonitoredPorts();

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.None });

            VerifyPortNotMonitored(0);
            VerifyPortNotMonitored(1);
            VerifyPortNotMonitored(2);
        }

        [Test]
        public void should_monitor_specials_season_when_specials_have_monitored_episodes()
        {
            GivenMonitoredPorts(0);

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.MonitorSpecials });

            VerifyPortMonitored(0);
        }

        private void VerifyPortMonitored(int platformId)
        {
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Single(n => n.PlatformId == platformId).Monitored), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        private void VerifyPortNotMonitored(int platformId)
        {
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => !s.Ports.Single(n => n.PlatformId == platformId).Monitored), It.IsAny<bool>(), It.IsAny<bool>()));
        }
    }
}
