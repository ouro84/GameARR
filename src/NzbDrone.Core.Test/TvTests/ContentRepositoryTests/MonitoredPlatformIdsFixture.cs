using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentRepositoryTests
{
    [TestFixture]
    public class MonitoredPlatformIdsFixture : DbTest<ContentRepository, Content>
    {
        private void GivenContent(int platformId, bool isGameMonitored, bool isMonitored)
        {
            var igdbId = (platformId * 10) + Db.All<Game>().Count;
            var game = Db.Insert(new Game { IgdbId = igdbId, Title = $"Game {igdbId}", CleanTitle = $"game{igdbId}", Monitored = isGameMonitored });

            Db.Insert(new Content { GameId = game.Id, PlatformId = platformId, ContentNumber = Content.BaseGameNumber, Monitored = isMonitored });
        }

        [Test]
        public void should_give_once_the_platforms_that_have_a_monitored_content_of_a_monitored_game()
        {
            GivenContent(1, true, true);
            GivenContent(1, true, true);
            GivenContent(2, true, false);
            GivenContent(3, false, true);
            GivenContent(4, true, true);

            Subject.GetMonitoredPlatformIds().Should().BeEquivalentTo([1, 4]);
        }
    }
}
