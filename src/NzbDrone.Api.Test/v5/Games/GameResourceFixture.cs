using FluentAssertions;
using NUnit.Framework;
using Sonarr.Api.V5.Games;

namespace NzbDrone.Api.Test.v5.Games
{
    [TestFixture]
    public class GameResourceFixture
    {
        [Test]
        public void should_broadcast_games_under_the_name_the_frontend_listens_to()
        {
            // SignalRListener.tsx dispatches on this name, which derives from the class name
            new GameResource().ResourceName.Should().Be("game");
        }
    }
}
