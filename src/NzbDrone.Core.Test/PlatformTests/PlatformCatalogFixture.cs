using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.Test.PlatformTests
{
    [TestFixture]
    public class PlatformCatalogFixture
    {
        [Test]
        public void should_list_the_platforms_of_the_v1()
        {
            PlatformCatalog.All.Where(p => p.IsSupported).Select(p => p.Name).Should().BeEquivalentTo(
                "PC",
                "NES",
                "SNES",
                "N64",
                "GameCube",
                "Wii",
                "Wii U",
                "Switch",
                "Game Boy",
                "Game Boy Color",
                "Game Boy Advance",
                "DS",
                "3DS",
                "PS1",
                "PS2",
                "PS3",
                "PSP",
                "PS Vita",
                "Master System",
                "Mega Drive",
                "Saturn",
                "Dreamcast",
                "Xbox",
                "Xbox 360");
        }

        [Test]
        public void should_have_unique_keys()
        {
            PlatformCatalog.All.Select(p => p.Key).Should().OnlyHaveUniqueItems();
        }

        [Test]
        public void should_find_each_platform_by_its_labels()
        {
            foreach (var platform in PlatformCatalog.All)
            {
                platform.Labels.Should().OnlyContain(l => PlatformCatalog.FindByLabel(l) == platform);
            }
        }

        [TestCase("SWITCH 2", "switch2")]
        [TestCase("Wii U", "wiiu")]
        [TestCase("Mega-Drive", "megadrive")]
        public void should_ignore_case_and_separators_in_labels(string label, string expected)
        {
            PlatformCatalog.FindByLabel(label).Key.Should().Be(expected);
        }

        [TestCase("ANDROID")]
        [TestCase("XBOX ONE")]
        [TestCase("")]
        public void should_not_find_unknown_label(string label)
        {
            PlatformCatalog.FindByLabel(label).Should().BeNull();
        }
    }
}
