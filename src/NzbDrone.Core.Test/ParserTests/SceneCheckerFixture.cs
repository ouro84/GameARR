using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SceneCheckerFixture
    {
        [TestCase("Ghost.of.Tsushima.DIRECTORS.CUT.v1053.9.1110.1020-RUNE")]
        [TestCase("FINAL.FANTASY.XV.POCKET.EDITION-RUNE")]
        public void should_return_true_for_scene_names(string title)
        {
            SceneChecker.IsSceneTitle(title).Should().BeTrue();
        }

        [TestCase("Something")]
        [TestCase("86de66b7ef385e2fa56a3e41b98481ea1658bfab")]
        [TestCase("Supraland-PLAZA", Description = "no dot")]
        [TestCase("Supraland (Europe)")]
        [TestCase("Resident.Evil.4.v1.0", Description = "no group")]
        public void should_return_false_for_non_scene_names(string title)
        {
            SceneChecker.IsSceneTitle(title).Should().BeFalse();
        }
    }
}
