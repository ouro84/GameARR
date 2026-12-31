using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Preferences;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class UpgradeSpecificationFixture : CoreTest<UpgradableSpecification>
    {
        private static readonly ReleaseCriteria French = PreferenceProfileTestHelpers.GetCriteria(Language.French);
        private static readonly ReleaseCriteria English = PreferenceProfileTestHelpers.GetCriteria(Language.English);
        private static readonly ReleaseCriteria Spanish = PreferenceProfileTestHelpers.GetCriteria(Language.Spanish);
        private static readonly ReleaseCriteria NoCriteria = PreferenceProfileTestHelpers.GetCriteria();

        private static readonly ReleaseCriteria Multi = new() { IsMultiLanguage = true };

        private PreferenceProfile _profile;

        [SetUp]
        public void Setup()
        {
            _profile = PreferenceProfileTestHelpers.GetPlatform().PreferenceProfile;
        }

        [Test]
        public void should_be_upgradable_when_candidate_is_preferred()
        {
            Subject.IsUpgradable(_profile, Spanish, English).Should().Be(UpgradeableRejectReason.None);
            Subject.IsUpgradable(_profile, NoCriteria, Spanish).Should().Be(UpgradeableRejectReason.None);
        }

        [Test]
        public void should_not_be_upgradable_when_candidate_is_equal_or_worse()
        {
            Subject.IsUpgradable(_profile, English, English).Should().Be(UpgradeableRejectReason.HigherPreference);
            Subject.IsUpgradable(_profile, English, Spanish).Should().Be(UpgradeableRejectReason.HigherPreference);
        }

        [Test]
        public void should_not_be_upgradable_when_current_is_good_enough()
        {
            Subject.IsUpgradable(_profile, French, French).Should().Be(UpgradeableRejectReason.CutoffMet);
            Subject.IsUpgradable(_profile, Multi, French).Should().Be(UpgradeableRejectReason.CutoffMet);
        }

        [Test]
        public void should_not_be_upgradable_when_profile_does_not_allow_upgrades()
        {
            _profile.UpgradeAllowed = false;

            Subject.IsUpgradable(_profile, Spanish, English).Should().Be(UpgradeableRejectReason.UpgradesNotAllowed);
        }

        [Test]
        public void should_not_be_upgradable_when_the_release_of_the_current_item_is_unknown()
        {
            Subject.IsUpgradable(_profile, null, French).Should().Be(UpgradeableRejectReason.UnknownCriteria);
        }

        [Test]
        public void should_look_for_better_until_the_first_language_is_found()
        {
            Subject.CutoffNotMet(_profile, English).Should().BeTrue();
            Subject.CutoffNotMet(_profile, NoCriteria).Should().BeTrue();
            Subject.CutoffNotMet(_profile, French).Should().BeFalse();
            Subject.CutoffNotMet(_profile, Multi).Should().BeFalse();
        }

        [Test]
        public void should_not_look_for_better_when_upgrades_are_not_allowed()
        {
            _profile.UpgradeAllowed = false;

            Subject.CutoffNotMet(_profile, English).Should().BeFalse();
        }

        [Test]
        public void should_not_look_for_better_when_the_release_is_unknown()
        {
            Subject.CutoffNotMet(_profile, null).Should().BeFalse();
        }
    }
}
