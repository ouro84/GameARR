using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.Test.Profiles.Preferences
{
    [TestFixture]
    public class PreferenceProfileFixture
    {
        private static PreferenceProfile CreateDefault(string platformKey)
        {
            return PreferenceProfile.CreateDefault(PlatformCatalog.GetByKey(platformKey));
        }

        [Test]
        public void should_allow_french_then_english_by_default()
        {
            var languages = CreateDefault("ps2").Languages;

            languages.Where(l => l.Allowed).Select(l => l.Value).Should().Equal(Language.French, Language.English);
            languages.Take(2).Should().OnlyContain(l => l.Allowed);
            languages.Select(l => l.Value).Should().BeEquivalentTo(Language.All.Except([Language.Unknown, Language.Original]));
        }

        [Test]
        public void should_allow_the_default_regions()
        {
            var regions = CreateDefault("ps2").Regions;

            regions.Where(r => r.Allowed).Select(r => r.Value).Should().Equal(Region.Europe, Region.France, Region.World, Region.Usa, Region.Japan);
            regions.Take(5).Should().OnlyContain(r => r.Allowed);
            regions.Select(r => r.Value).Should().Contain(Region.Germany).And.NotContain(Region.Unknown).And.OnlyHaveUniqueItems();
        }

        // ES-DE does not read the last ones (measured on issue #7 on 2026-12-30)
        [TestCase("pc")]
        [TestCase("ps2", "ISO", "CHD", "IMG", "CSO")]
        [TestCase("switch", "NSP", "XCI", "NSZ", "XCZ")]
        [TestCase("3ds", "3DS", "CCI", "CIA")]
        [TestCase("ps3", "ISO", "JB", "PKG")]
        [TestCase("psvita", "VPK", "PKG")]
        [TestCase("xbox", "ISO", "XEX", "GOD")]
        [TestCase("xbox360", "ISO", "XEX", "GOD")]
        public void should_allow_every_format_with_those_es_de_cannot_read_last(string platformKey, params string[] expected)
        {
            var formats = CreateDefault(platformKey).Formats;

            formats.Select(f => f.Value).Should().Equal(expected);
            formats.Where(f => !f.Allowed).Should().BeEmpty();
        }

        [Test]
        public void should_prefer_verified_dumps_and_allow_upgrades_by_default()
        {
            var profile = CreateDefault("ps2");

            profile.PreferVerifiedDump.Should().BeTrue();
            profile.UpgradeAllowed.Should().BeTrue();
        }

        [Test]
        public void should_add_a_new_format_last_and_allowed()
        {
            var profile = CreateDefault("ps2");
            profile.Formats.RemoveAll(f => f.Value == "CHD");
            profile.Formats[0].Allowed = false;

            profile.AddMissingValues(PlatformCatalog.GetByKey("ps2"));

            profile.Formats.Select(f => f.Value).Should().Equal("ISO", "IMG", "CSO", "CHD");
            profile.Formats.Select(f => f.Allowed).Should().Equal(false, true, true, true);
        }

        [Test]
        public void should_add_missing_languages_and_regions_unwanted()
        {
            var profile = CreateDefault("ps2");
            profile.Languages = [new() { Value = Language.German, Allowed = true }];
            profile.Regions = [new() { Value = Region.Korea, Allowed = true }];

            profile.AddMissingValues(PlatformCatalog.GetByKey("ps2"));

            profile.Languages.Where(l => l.Allowed).Select(l => l.Value).Should().Equal(Language.German);
            profile.Languages.Should().HaveCount(PreferenceProfile.KnownLanguages.Count);
            profile.Regions.Where(r => r.Allowed).Select(r => r.Value).Should().Equal(Region.Korea);
            profile.Regions.Should().HaveCount(PreferenceProfile.KnownRegions.Count);
        }
    }
}
