using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ParsedContentInfoFixture : CoreTest
    {
        [TestCase(new[] { 1, 2, 3 }, "Ports 01-03")]
        [TestCase(new[] { 1, 3, 5 }, "Ports 01, 03, 05")]
        [TestCase(new[] { 2 }, "Port 02")]
        [TestCase(new int[0], "[Unknown Port]")]
        public void should_format_full_port(int[] platformIds, string expected)
        {
            var parsedContentInfo = new ParsedContentInfo { GameTitle = "Series Title", PlatformIds = [.. platformIds], FullPort = true };

            parsedContentInfo.ToString().Should().Contain(expected);
        }

        [TestCase("Series.Title.S01-S03.1080p.BluRay.x264-RlsGrp", ReleaseType.MultiPort)]
        [TestCase("Series.Title.S01.1080p.BluRay.x264-RlsGrp", ReleaseType.FullPort)]
        [TestCase("Series.Title.S01E01-E02.1080p.BluRay.x264-RlsGrp", ReleaseType.MultiContent)]
        [TestCase("Series.Title.S01E01.1080p.BluRay.x264-RlsGrp", ReleaseType.SingleContent)]
        public void should_get_release_type(string title, ReleaseType expected)
        {
            Parser.Parser.ParseTitle(title).ReleaseType.Should().Be(expected);
        }

        [Test]
        public void should_format_content_with_first_port()
        {
            var parsedContentInfo = new ParsedContentInfo { GameTitle = "Series Title", PlatformIds = [2], ContentNumbers = [5, 6] };

            parsedContentInfo.ToString().Should().Contain("S02E05-06");
        }
    }
}
