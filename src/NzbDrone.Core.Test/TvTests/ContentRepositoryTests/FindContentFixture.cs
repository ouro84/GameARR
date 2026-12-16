using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentRepositoryTests
{
    [TestFixture]
    public class FindContentFixture : DbTest<ContentRepository, Content>
    {
        private Content _episode1;

        [SetUp]
        public void Setup()
        {
            _episode1 = Builder<Content>.CreateNew()
                                       .With(e => e.GameId = 1)
                                       .With(e => e.PlatformId = 1)
                                       .With(e => e.ContentNumber = 3)
                                       .With(e => e.AbsoluteEpisodeNumber = 3)
                                       .BuildNew();

            _episode1 = Db.Insert(_episode1);
        }

        [Test]
        public void should_find_episode_by_standard_numbering()
        {
            Subject.Find(_episode1.GameId, _episode1.PlatformId, _episode1.ContentNumber)
                   .Id
                   .Should()
                   .Be(_episode1.Id);
        }

        [Test]
        public void should_not_find_episode_that_does_not_exist()
        {
            Subject.Find(_episode1.GameId, _episode1.PlatformId + 1, _episode1.ContentNumber)
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_find_episode_by_absolute_numbering()
        {
            Subject.Find(_episode1.GameId, _episode1.AbsoluteEpisodeNumber.Value)
                .Id
                .Should()
                .Be(_episode1.Id);
        }
    }
}
