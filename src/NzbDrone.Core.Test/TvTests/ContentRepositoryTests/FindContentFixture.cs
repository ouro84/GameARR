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
        private Content _content1;

        [SetUp]
        public void Setup()
        {
            _content1 = Builder<Content>.CreateNew()
                                       .With(e => e.GameId = 1)
                                       .With(e => e.PlatformId = 1)
                                       .With(e => e.ContentNumber = 3)
                                       .With(e => e.AbsoluteEpisodeNumber = 3)
                                       .BuildNew();

            _content1 = Db.Insert(_content1);
        }

        [Test]
        public void should_find_episode_by_standard_numbering()
        {
            Subject.Find(_content1.GameId, _content1.PlatformId, _content1.ContentNumber)
                   .Id
                   .Should()
                   .Be(_content1.Id);
        }

        [Test]
        public void should_not_find_content_that_does_not_exist()
        {
            Subject.Find(_content1.GameId, _content1.PlatformId + 1, _content1.ContentNumber)
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_find_episode_by_absolute_numbering()
        {
            Subject.Find(_content1.GameId, _content1.AbsoluteEpisodeNumber.Value)
                .Id
                .Should()
                .Be(_content1.Id);
        }
    }
}
