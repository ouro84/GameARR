using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class NormalizeContentTitleFixture : CoreTest
    {
        [TestCase("Episode Title", "episode title")]
        [TestCase("A.B,C;", "a b c")]
        [TestCase("Episode  Title", "episode title")]
        [TestCase("French Title (1)", "french title")]
        public void should_normalize_content_title(string input, string expected)
        {
            var result = Parser.Parser.NormalizeContentTitle(input);

            result.Should().Be(expected);
        }
    }
}
