using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class GameAddedHandlerFixture : CoreTest<GameAddedHandler>
    {
        [Test]
        public void should_only_refresh_a_game_whose_contents_are_not_known([Values] bool isRefreshed)
        {
            Subject.Handle(new GameAddedEvent(new Game { Id = 5 }, isRefreshed));

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<RefreshGameCommand>(c => c.IsNewGame && c.GameIds.Single() == 5), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()),
                      isRefreshed ? Times.Never() : Times.Once());
        }
    }
}
