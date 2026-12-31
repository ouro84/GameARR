using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Preferences;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class AllowedByPreferenceProfileSpecificationFixture : CoreTest<AllowedByPreferenceProfileSpecification>
    {
        private RemoteContent _remoteContent;
        private ReleaseCriteria _criteria;

        [SetUp]
        public void Setup()
        {
            var profile = PreferenceProfile.CreateDefault(PlatformCatalog.GetByKey("ps2"));
            profile.Formats.Find(f => f.Value == "CSO").Allowed = false;

            _criteria = new ReleaseCriteria();

            _remoteContent = new RemoteContent
            {
                Platform = new Platform { Key = "ps2", PreferenceProfile = profile },
                ParsedContentInfo = new ParsedContentInfo { Criteria = _criteria }
            };
        }

        private void AssertAccepted()
        {
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        private void AssertRejected(DownloadRejectionReason reason, string message)
        {
            var decision = Subject.IsSatisfiedBy(_remoteContent, new());

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(reason);
            decision.Message.Should().Be(message);
        }

        [Test]
        public void should_accept_a_release_that_names_no_criterion()
        {
            AssertAccepted();
        }

        [Test]
        public void should_reject_an_unwanted_language()
        {
            _criteria.Languages = [Language.Japanese];

            AssertRejected(DownloadRejectionReason.LanguageNotWanted, "Language Japanese is not wanted");
        }

        [Test]
        public void should_name_every_unwanted_language()
        {
            _criteria.Languages = [Language.Japanese, Language.German];

            AssertRejected(DownloadRejectionReason.LanguageNotWanted, "Languages Japanese, German are not wanted");
        }

        [Test]
        public void should_accept_an_unwanted_language_beside_a_wanted_one()
        {
            _criteria.Languages = [Language.Japanese, Language.English];

            AssertAccepted();
        }

        [Test]
        public void should_not_reject_the_language_of_a_multi_language_release()
        {
            _criteria.Languages = [Language.German];
            _criteria.IsMultiLanguage = true;

            AssertAccepted();
        }

        [Test]
        public void should_reject_an_unwanted_region()
        {
            _criteria.Regions = [Region.Germany];

            AssertRejected(DownloadRejectionReason.RegionNotWanted, "Region Germany is not wanted");
        }

        [Test]
        public void should_accept_an_unknown_region()
        {
            _criteria.Regions = [Region.Unknown];

            AssertAccepted();
        }

        [Test]
        public void should_reject_an_unwanted_format()
        {
            _criteria.Formats = ["CSO"];

            AssertRejected(DownloadRejectionReason.FormatNotWanted, "Format CSO is not wanted");
        }

        [Test]
        public void should_reject_a_format_even_if_the_language_and_the_region_are_wanted()
        {
            _criteria.Languages = [Language.French];
            _criteria.Regions = [Region.Europe];
            _criteria.Formats = new List<string> { "CSO" };

            AssertRejected(DownloadRejectionReason.FormatNotWanted, "Format CSO is not wanted");
        }
    }
}
