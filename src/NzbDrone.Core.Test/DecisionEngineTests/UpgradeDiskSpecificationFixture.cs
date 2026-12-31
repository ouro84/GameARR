using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class UpgradeDiskSpecificationFixture : CoreTest<UpgradeDiskSpecification>
    {
        private ContentFile _firstFile;
        private ContentFile _secondFile;
        private RemoteContent _remoteContent;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IUpgradableSpecification>(Mocker.Resolve<UpgradableSpecification>());

            _firstFile = new ContentFile { Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English) };
            _secondFile = new ContentFile { Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English) };

            _remoteContent = new RemoteContent
            {
                Game = new Game(),
                Platform = PreferenceProfileTestHelpers.GetPlatform(),
                ParsedContentInfo = new ParsedContentInfo { Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.French) },
                Contents = new List<Content>
                {
                    new Content { ContentFile = _firstFile, ContentFileId = 1 },
                    new Content { ContentFile = _secondFile, ContentFileId = 2 },
                    new Content { ContentFile = null }
                }
            };
        }

        private void AssertAccepted()
        {
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        private void AssertRejected(DownloadRejectionReason reason)
        {
            var decision = Subject.IsSatisfiedBy(_remoteContent, new());

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(reason);
        }

        [Test]
        public void should_accept_if_contents_have_no_existing_file()
        {
            _remoteContent.Contents.ForEach(c => c.ContentFileId = 0);

            AssertAccepted();
        }

        [Test]
        public void should_accept_if_file_is_no_longer_available()
        {
            _remoteContent.Contents = new List<Content> { new Content { ContentFile = new LazyLoaded<ContentFile>(null), ContentFileId = 1 } };

            AssertAccepted();
        }

        [Test]
        public void should_accept_if_release_is_preferred_to_every_file()
        {
            AssertAccepted();
        }

        [Test]
        public void should_reject_if_release_is_equal_to_the_file()
        {
            _remoteContent.ParsedContentInfo.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English);

            AssertRejected(DownloadRejectionReason.DiskHigherPreference);
        }

        [Test]
        public void should_reject_if_release_is_worse_than_the_file()
        {
            _remoteContent.ParsedContentInfo.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.Spanish);

            AssertRejected(DownloadRejectionReason.DiskHigherPreference);
        }

        [Test]
        public void should_reject_if_only_one_file_can_be_improved()
        {
            _firstFile.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.Spanish);
            _remoteContent.ParsedContentInfo.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English);

            AssertRejected(DownloadRejectionReason.DiskHigherPreference);
        }

        [Test]
        public void should_reject_if_the_file_already_is_the_best()
        {
            _firstFile.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.French);

            AssertRejected(DownloadRejectionReason.DiskCutoffMet);
        }

        [Test]
        public void should_reject_if_the_release_of_the_file_is_unknown()
        {
            _firstFile.Criteria = null;

            AssertRejected(DownloadRejectionReason.DiskUnknownCriteria);
        }

        [Test]
        public void should_reject_if_the_profile_does_not_allow_upgrades()
        {
            _remoteContent.Platform.PreferenceProfile.UpgradeAllowed = false;

            AssertRejected(DownloadRejectionReason.DiskUpgradesNotAllowed);
        }

        [Test]
        public void should_not_replace_a_file_for_a_better_quality_or_revision()
        {
            _firstFile.Quality = new QualityModel(Quality.SDTV);
            _secondFile.Quality = new QualityModel(Quality.SDTV);
            _remoteContent.ParsedContentInfo.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English);
            _remoteContent.ParsedContentInfo.Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 2));

            AssertRejected(DownloadRejectionReason.DiskHigherPreference);
        }

        [Test]
        public void should_not_replace_a_file_for_a_better_custom_format_score()
        {
            var customFormat = new CustomFormat("Repack") { Id = 1 };

            _remoteContent.Platform.PreferenceProfile.CustomFormatItems = [new ProfileFormatItem { Format = customFormat, Score = 100 }];
            _remoteContent.ParsedContentInfo.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English);
            _remoteContent.CustomFormats = [customFormat];
            _remoteContent.CustomFormatScore = 100;

            AssertRejected(DownloadRejectionReason.DiskHigherPreference);
        }
    }
}
