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
                "Mac",
                "Linux",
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

        // ES-DE reads one folder for each platform: two platforms in the same one would be mixed
        [Test]
        public void should_give_each_supported_platform_its_own_es_de_folder()
        {
            var folders = PlatformCatalog.All.Where(p => p.IsSupported && p.Key is not ("mac" or "linux")).Select(p => p.EsDeFolder).ToList();

            folders.Should().NotContainNulls();
            folders.Should().OnlyHaveUniqueItems();
        }

        // ES-DE has no system for them: "macintosh" is the one of the old Macintosh (read on 2027-01-01)
        [TestCase("mac")]
        [TestCase("linux")]
        public void should_give_no_es_de_folder_to_mac_and_linux(string key)
        {
            PlatformCatalog.GetByKey(key).EsDeFolder.Should().BeNull();
        }

        [Test]
        public void should_only_accept_any_format_for_a_computer()
        {
            PlatformCatalog.All.Where(p => p.AcceptsAnyFormat).Select(p => p.Key).Should().Equal("pc", "mac", "linux");
        }

        // The systems whose extensions hold .m3u in es_systems.xml, on Windows and on Linux (read on 2026-12-31)
        [Test]
        public void should_know_the_platforms_whose_playlists_es_de_reads()
        {
            PlatformCatalog.All.Where(p => p.ReadsPlaylists).Select(p => p.EsDeFolder).Should().BeEquivalentTo(
                "dreamcast",
                "gc",
                "mastersystem",
                "megadrive",
                "ps2",
                "psx",
                "saturn",
                "wii");
        }

        [Test]
        public void should_have_unique_keys()
        {
            PlatformCatalog.All.Select(p => p.Key).Should().OnlyHaveUniqueItems();
        }

        // Identifiers measured on IGDB on 2026-12-30
        [TestCase("pc", 6)]
        [TestCase("mac", 14)] // measured on 2027-01-01, as 3, 137 and 159
        [TestCase("linux", 3)]
        [TestCase("nes", 18, 99)]
        [TestCase("snes", 19, 58)]
        [TestCase("n64", 4)]
        [TestCase("gamecube", 21)]
        [TestCase("wii", 5)]
        [TestCase("wiiu", 41)]
        [TestCase("switch", 130)]
        [TestCase("gb", 33)]
        [TestCase("gbc", 22)]
        [TestCase("gba", 24)]
        [TestCase("ds", 20, 159)]
        [TestCase("3ds", 37, 137)]
        [TestCase("ps1", 7)]
        [TestCase("ps2", 8)]
        [TestCase("ps3", 9)]
        [TestCase("psp", 38)]
        [TestCase("psvita", 46)]
        [TestCase("mastersystem", 64)]
        [TestCase("megadrive", 29)]
        [TestCase("saturn", 32)]
        [TestCase("dreamcast", 23)]
        [TestCase("xbox", 11)]
        [TestCase("xbox360", 12)]
        [TestCase("switch2", 508)]
        [TestCase("ps4", 48)]
        [TestCase("ps5", 167)]
        public void should_give_the_igdb_identifiers_of_a_platform(string key, params int[] expected)
        {
            PlatformCatalog.All.Single(p => p.Key == key).IgdbIds.Should().Equal(expected);
        }

        [Test]
        public void should_have_unique_igdb_identifiers()
        {
            PlatformCatalog.All.Should().OnlyContain(p => p.IgdbIds.Any());
            PlatformCatalog.All.SelectMany(p => p.IgdbIds).Should().OnlyHaveUniqueItems();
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
