using System.Collections.Generic;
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
    public class FindContentByTitleFixture : CoreTest<ContentService>
    {
        private List<Content> _contents;

        [SetUp]
        public void Setup()
        {
            _contents = Builder<Content>.CreateListOfSize(5)
                                        .Build()
                                        .ToList();
        }

        private void GivenContentsWithTitles(params string[] titles)
        {
            for (var i = 0; i < titles.Length; i++)
            {
                _contents[i].Title = titles[i];
            }

            Mocker.GetMock<IContentRepository>()
                  .Setup(s => s.GetContents(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(_contents);
        }

        [Test]
        public void should_find_content_by_title()
        {
            const string expectedTitle = "A Journey to the Highlands";
            GivenContentsWithTitles(expectedTitle);

            Subject.FindContentByTitle(1, 1, "Downton.Abbey.A.Journey.To.The.Highlands.720p.BluRay.x264-aAF")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_prefer_longer_match()
        {
            const string expectedTitle = "Inside The Walking Dead: Walker University";
            GivenContentsWithTitles("Inside The Walking Dead", expectedTitle);

            Subject.FindContentByTitle(1, 1, "The.Walking.Dead.S04.Special.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_return_null_when_no_match_is_found()
        {
            GivenContentsWithTitles();

            Subject.FindContentByTitle(1, 1, "The.Walking.Dead.S04.Special.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F")
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_handle_e00_specials()
        {
            const string expectedTitle = "Inside The Walking Dead: Walker University";
            GivenContentsWithTitles("Inside The Walking Dead", expectedTitle, "Inside The Walking Dead Walker University 2");

            Subject.FindContentByTitle(1, 1, "The.Walking.Dead.S04E00.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [TestCase("Dead.Man.Walking.S04E00.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F", "Inside The Walking Dead: Walker University", new[] { "Inside The Walking Dead", "Inside The Walking Dead Walker University 2" })]
        [TestCase("Who.1999.S11E00.Twice.Upon.A.Time.1080p.AMZN.WEB-DL.DDP5.1.H.264-NTb", "Twice Upon A Time", new[] { "Last Christmas" })]
        [TestCase("Who.1999.S11E00.Twice.Upon.A.Time.Christmas.Special.720p.HDTV.x264-FoV", "Twice Upon A Time", new[] { "Last Christmas" })]
        [TestCase("Who.1999.S10E00.Christmas.Special.The.Return.Of.Doctor.Mysterio.1080p.BluRay.x264-OUIJA", "The Return Of Doctor Mysterio", new[] { "Doctor Mysterio" })]
        public void should_handle_special(string releaseTitle, string expectedTitle, string[] rejectedTitles)
        {
            GivenContentsWithTitles(rejectedTitles.Concat(new[] { expectedTitle }).ToArray());

            var content = Subject.FindContentByTitle(1, 0, releaseTitle);

            content.Should().NotBeNull();
            content.Title.Should().Be(expectedTitle);
        }

        [Test]
        public void should_handle_special_with_apostrophe_in_title()
        {
            var releaseTitle = "The.Profit.S06E00.An.Inside.Look-Sweet.Petes.720p.HDTV.";
            var title = "An Inside Look- Sweet Petes";

            GivenContentsWithTitles(title);

            var content = Subject.FindContentByTitle(1, 0, releaseTitle);

            content.Should().NotBeNull();
            content.Title.Should().Be(title);
        }
    }
}
