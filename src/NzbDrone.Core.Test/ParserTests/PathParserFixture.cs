using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class PathParserFixture : CoreTest
    {
        [TestCase(@"C:\Downloads\[PS2] Resident Evil 4 [EU-MULTI] ISO\re4.iso", "Resident Evil 4", "ps2")]
        [TestCase(@"C:\Downloads\[SWITCH] Hollow.Knight (v1.4.3.2) [EUR - MULTI] XCI\ba27283b17c00d01193eacc02a8ba98eeb523a76.xci", "Hollow Knight", "switch")]
        [TestCase(@"C:\Downloads\[NGC] Super Smash Bros. Melee (v1.02) [US - EN] ISO.iso", "Super Smash Bros. Melee", "gamecube")]
        [TestCase(@"C:\Games\Resident Evil 4\[PS2] Resident Evil 4 [EU-MULTI] ISO.iso", "Resident Evil 4", "ps2")]
        [TestCase(@"C:\Downloads\Supraland-PLAZA\setup.exe", "setup", null)]
        public void should_parse_from_path(string path, string gameTitle, string platformKey)
        {
            var result = Parser.Parser.ParsePath(path.AsOsAgnostic());

            result.GameTitle.Should().Be(gameTitle);
            result.PlatformKey.Should().Be(platformKey);
        }
    }
}
