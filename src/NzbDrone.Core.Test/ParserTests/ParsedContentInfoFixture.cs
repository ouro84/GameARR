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

        [Test]
        public void should_format_content_with_first_port()
        {
            var parsedContentInfo = new ParsedContentInfo { GameTitle = "Series Title", PlatformIds = [2], ContentNumbers = [5, 6] };

            parsedContentInfo.ToString().Should().Contain("S02E05-06");
        }
    }
}
