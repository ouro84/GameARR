using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.GameStats;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Games;

namespace NzbDrone.Api.Test.v5.Games
{
    [TestFixture]
    public class GameControllerFixture : TestBase<GameController>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = new Game
            {
                Id = 1,
                Ports = new List<Port>
                {
                    new Port { PlatformId = 19, Monitored = true },
                    new Port { PlatformId = 48, Monitored = false }
                }
            };

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(1))
                  .Returns(_game);

            Mocker.GetMock<IGameStatisticsService>()
                  .Setup(s => s.GameStatistics(1))
                  .Returns(new GameStatistics());
        }

        // A DLC can be monitored while its port is not: unmonitoring the port again must reach it
        [TestCase(19, true)]
        [TestCase(19, false)]
        [TestCase(48, true)]
        [TestCase(48, false)]
        public void should_apply_the_monitoring_of_a_port_to_its_contents(int platformId, bool monitored)
        {
            var result = Subject.UpdatePortMonitored(1, new PortResource { PlatformId = platformId, Monitored = monitored });

            result.Result.Should().BeOfType<Ok<PortResource>>().Subject.Value.Monitored.Should().Be(monitored);

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByPort(1, platformId, monitored), Times.Once());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(_game, true, true), Times.Once());
        }

        [Test]
        public void should_not_change_any_content_when_the_game_has_no_such_port()
        {
            var result = Subject.UpdatePortMonitored(1, new PortResource { PlatformId = 6, Monitored = true });

            result.Result.Should().BeOfType<NotFound>();

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByPort(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>()), Times.Never());
        }
    }
}
