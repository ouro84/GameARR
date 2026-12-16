using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentServiceTests
{
    [TestFixture]
    public class ByAirDateFixture : CoreTest<ContentService>
    {
        private const int GAME_ID = 1;
        private const string AIR_DATE = "2014-04-02";

        private Content CreateContent(int platformId, int contentNumber)
        {
            var content = Builder<Content>.CreateNew()
                                          .With(e => e.GameId = 1)
                                          .With(e => e.PlatformId = platformId)
                                          .With(e => e.ContentNumber = contentNumber)
                                          .With(e => e.AirDate = AIR_DATE)
                                          .BuildNew();

            return content;
        }

        private void GivenContents(params Content[] contents)
        {
            Mocker.GetMock<IContentRepository>()
                  .Setup(s => s.Find(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(contents.ToList());
        }

        [Test]
        public void should_throw_when_multiple_regular_episodes_are_found_and_not_part_provided()
        {
            GivenContents(CreateContent(1, 1), CreateContent(2, 1));

            Assert.Throws<InvalidOperationException>(() => Subject.FindContent(GAME_ID, AIR_DATE, null));
        }

        [Test]
        public void should_return_null_when_finds_no_content()
        {
            GivenContents();

            Subject.FindContent(GAME_ID, AIR_DATE, null).Should().BeNull();
        }

        [Test]
        public void should_get_episode_when_single_episode_exists_for_air_date()
        {
            GivenContents(CreateContent(1, 1));

            Subject.FindContent(GAME_ID, AIR_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_episode_when_regular_episode_and_special_share_the_same_air_date()
        {
            GivenContents(CreateContent(1, 1), CreateContent(0, 1));

            Subject.FindContent(GAME_ID, AIR_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_special_when_its_the_only_episode_for_the_date_provided()
        {
            GivenContents(CreateContent(0, 1));

            Subject.FindContent(GAME_ID, AIR_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_episode_when_two_regular_episodes_share_the_same_air_date_and_part_is_provided()
        {
            var content1 = CreateContent(1, 1);
            var content2 = CreateContent(1, 2);

            GivenContents(content1, content2);

            Subject.FindContent(GAME_ID, AIR_DATE, 1).Should().Be(content1);
            Subject.FindContent(GAME_ID, AIR_DATE, 2).Should().Be(content2);
        }
    }
}
