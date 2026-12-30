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
                                     .With(s => s.Status = GameStatusType.Released)
                                     .With(s => s.Ports = new List<Port>
                                                            {
                                                                new Port { PlatformId = 0, Monitored = true },
                                                                new Port { PlatformId = 1, Monitored = true },
                                                                new Port { PlatformId = 2, Monitored = true }
                                                            })
                                     .Build();

            GivenMonitoredPorts(_game.Ports.Where(s => s.Monitored)
                                                 .Select(s => s.PlatformId)
                                                 .ToArray());
        }

        private void GivenMonitoredPorts(params int[] platformIds)
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.SetContentMonitoredByGame(It.IsAny<int>(), It.IsAny<MonitorTypes>()))
                  .Returns(platformIds.ToList());
        }

        private void GivenUnmonitoredGamePorts()
        {
            _game.Ports.ForEach(p => p.Monitored = false);
        }

        [Test]
        public void should_update_game_without_applying_an_option_when_options_are_null()
        {
            Subject.SetContentMonitoredStatus(_game, null);

            VerifyNoOptionApplied();
        }

        [Test]
        public void should_update_game_without_applying_an_option_when_monitor_is_not_provided()
        {
            _game.Ports[1].Monitored = false;

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions());

            VerifyNoOptionApplied();
            VerifyPortMonitored(0);
            VerifyPortNotMonitored(1);
            VerifyPortMonitored(2);
        }

        [Test]
        public void should_do_nothing_when_skip()
        {
            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Skip });

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByGame(It.IsAny<int>(), It.IsAny<MonitorTypes>()), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_apply_the_option_to_the_contents_of_the_game()
        {
            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByGame(_game.Id, MonitorTypes.Missing), Times.Once());
        }

        [TestCase(GameStatusType.Released)]
        [TestCase(GameStatusType.Upcoming)]
        [TestCase(GameStatusType.Cancelled)]
        [TestCase(GameStatusType.Deleted)]
        public void should_monitor_every_port_when_monitoring_all(GameStatusType status)
        {
            _game.Status = status;

            GivenUnmonitoredGamePorts();
            GivenMonitoredPorts(1);

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.All });

            VerifyPortMonitored(0);
            VerifyPortMonitored(1);
            VerifyPortMonitored(2);
        }

        [TestCase(GameStatusType.Released)]
        [TestCase(GameStatusType.Upcoming)]
        public void should_monitor_every_port_when_monitoring_future_and_game_can_get_new_contents(GameStatusType status)
        {
            _game.Status = status;

            GivenUnmonitoredGamePorts();
            GivenMonitoredPorts(1);

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyPortMonitored(0);
            VerifyPortMonitored(1);
            VerifyPortMonitored(2);
        }

        [TestCase(GameStatusType.Cancelled)]
        [TestCase(GameStatusType.Deleted)]
        public void should_only_monitor_ports_with_monitored_contents_when_monitoring_future_and_game_is_over(GameStatusType status)
        {
            _game.Status = status;

            GivenMonitoredPorts(1);

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyPortNotMonitored(0);
            VerifyPortMonitored(1);
            VerifyPortNotMonitored(2);
        }

        [Test]
        public void should_monitor_port_with_monitored_contents()
        {
            GivenMonitoredPorts(1);

            Subject.SetContentMonitoredStatus(_game, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            VerifyPortNotMonitored(0);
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

        private void VerifyNoOptionApplied()
        {
            // The contents follow the ports toggled by the caller
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(_game, true, true), Times.Once());

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByGame(It.IsAny<int>(), It.IsAny<MonitorTypes>()), Times.Never());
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
