using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ParsedContentInfoFixture : CoreTest
    {
        [TestCase("[PS2] Resident Evil 4 [EU-MULTI] ISO", "Resident Evil 4 - ps2 ")]
        [TestCase("Supraland-PLAZA", "Supraland - [Unknown Platform] ")]
        public void should_show_the_game_and_its_platform(string title, string expected)
        {
            GameReleaseParser.Parse(title).ToString().Should().StartWith(expected);
        }
    }
}
