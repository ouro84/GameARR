using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.GameServiceTests
{
    [TestFixture]
    public class FindByTitleInexactFixture : CoreTest<GameService>
    {
        private void GivenSeries(params Game[] series)
        {
            Mocker.GetMock<IGameRepository>()
                .Setup(s => s.FindByTitleInexact(It.IsAny<string>()))
                .Returns(new List<Game>(series));
        }

        [Test]
        public void should_return_series_when_multiple_match_only_by_original_title()
        {
            var first = new Game { Title = "Translated One", CleanTitle = "translatedone", CleanOriginalTitle = "kaguya" };
            var second = new Game { Title = "Translated Two", CleanTitle = "translatedtwo", CleanOriginalTitle = "railgun" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Kaguya Railgun 1080p").Should().Be(first);
        }

        [Test]
        public void should_prefer_leftmost_match_across_title_and_original_title()
        {
            var first = new Game { Title = "Railgun", CleanTitle = "railgun" };
            var second = new Game { Title = "Translated", CleanTitle = "translated", CleanOriginalTitle = "kaguya" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Kaguya Railgun 1080p").Should().Be(second);
        }

        [Test]
        public void should_return_longest_match_when_multiple_series_match()
        {
            var longest = new Game { Id = 2, Title = "Show Extra", CleanTitle = "showextra" };

            GivenSeries(new Game { Id = 1, Title = "Show", CleanTitle = "show" }, longest);

            Subject.FindByTitleInexact("Show.Extra.Special.Title").Should().Be(longest);
        }

        [Test]
        public void should_return_series_when_its_title_and_original_title_are_the_same()
        {
            var match = new Game { Id = 2, Title = "Show Extra", CleanTitle = "showextra", CleanOriginalTitle = "showextra" };

            GivenSeries(new Game { Id = 1, Title = "Show", CleanTitle = "show" }, match);

            Subject.FindByTitleInexact("Show.Extra.Special.Title").Should().Be(match);
        }

        [Test]
        public void should_return_null_when_multiple_series_match_equally()
        {
            GivenSeries(new Game { Id = 1, Title = "Show", CleanTitle = "show" },
                        new Game { Id = 2, Title = "Show", CleanTitle = "show" });

            Subject.FindByTitleInexact("Show.Special.Title").Should().BeNull();
        }
    }
}
