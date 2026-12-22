using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class DefaultPlatformParserFixture : CoreTest
    {
        [TestCase("The.Big.Series.Leader.Part.2.DSR.XviD-SYS", "The Big Series Leader", 2)]
        [TestCase("kill-roy-was-here-e07-720p", "kill-roy-was-here", 7)]
        [TestCase("Series and Show 2012 Part 1 REPACK 720p HDTV x264 2HD", "Series and Show 2012", 1)]
        [TestCase("Series Show.2016.E04.Power.720p.WEB-DL.DD5.1.H.264-MARS", "Series Show 2016", 4)]

        // [TestCase("Killroy.Jumped.And.Was.Here.EP02.Episode.Title.DVDRiP.XviD-DEiTY", "Killroy.Jumped.And.Was.Here", 2)]
        // [TestCase("", "", 0)]
        public void should_parse_content_without_platform(string postTitle, string title, int contentNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ContentNumbers.Should().HaveCount(1);
            result.PlatformIds.Should().Equal(1);
            result.ContentNumbers.First().Should().Be(contentNumber);
            result.GameTitle.Should().Be(title);
            result.FullPort.Should().BeFalse();
        }

        [TestCase("It's a Series Title.E56.190121.720p-NEXT.mp4", "It's a Series Title", 56)]
        [TestCase("My Only Series Title.E37.190120.1080p-NEXT.mp4", "My Only Series Title", 37)]
        [TestCase("Series.E191.190121.720p-NEXT.mp4", "Series", 191)]
        [TestCase("The Series Title Challenge.E932.190120.720p-NEXT.mp4", "The Series Title Challenge", 932)]
        [TestCase("백번의 추억.E12.251019.1080p-F1RST", "백번의 추억", 12)]
        [TestCase("나는 SOLO <나는 솔로>.E223.251015.1080p-F1RST", "나는 SOLO 나는 솔로", 223)]
        [TestCase("나는 SOLO 그 후, 사랑은 계속된다(나솔사계).E135.251016.1080p-F1RST", "나는 SOLO 그 후, 사랑은 계속된다(나솔사계)", 135)]

        // [TestCase("", "", 0)]
        public void should_parse_korean_content_without_platform(string postTitle, string title, int contentNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ContentNumbers.Should().HaveCount(1);
            result.PlatformIds.Should().Equal(1);
            result.ContentNumbers.First().Should().Be(contentNumber);
            result.GameTitle.Should().Be(title);
            result.FullPort.Should().BeFalse();
        }
    }
}
