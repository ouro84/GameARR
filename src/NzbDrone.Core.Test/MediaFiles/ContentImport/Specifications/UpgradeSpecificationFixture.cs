using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Specifications
{
    [TestFixture]
    public class UpgradeSpecificationFixture : CoreTest<UpgradeSpecification>
    {
        private Platform _platform;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IUpgradableSpecification>(Mocker.Resolve<UpgradableSpecification>());

            _platform = PreferenceProfileTestHelpers.GetPlatform();

            _localContent = new LocalContent
            {
                Path = @"C:\Test\Okami\Okami.iso",
                Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English),
                Game = new Game(),
                Contents = new List<Content>()
            };

            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(It.IsAny<int>())).Returns(_platform);
        }

        private void GivenExistingFile(ReleaseCriteria criteria)
        {
            _localContent.Contents.Add(new Content
            {
                PlatformId = _platform.Id,
                ContentFileId = 1,
                ContentFile = new LazyLoaded<ContentFile>(new ContentFile { Criteria = criteria })
            });
        }

        private void GivenExistingFile(params Language[] languages)
        {
            GivenExistingFile(PreferenceProfileTestHelpers.GetCriteria(languages));
        }

        private void GivenGrabbed(ReleaseSourceType source)
        {
            var history = new ContentHistory { ContentId = 1 };
            history.Data[ContentHistory.RELEASE_SOURCE] = source.ToString();

            _localContent.Release = new GrabbedReleaseInfo(new List<ContentHistory> { history });
        }

        private void AssertAccepted()
        {
            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        private void AssertRejected(ImportRejectionReason reason)
        {
            var decision = Subject.IsSatisfiedBy(_localContent, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(reason);
        }

        [Test]
        public void should_accept_if_contents_have_no_file()
        {
            _localContent.Contents = new List<Content> { new Content(), new Content() };

            AssertAccepted();
        }

        [Test]
        public void should_accept_if_content_file_is_null()
        {
            _localContent.Contents.Add(new Content { ContentFileId = 1, ContentFile = new LazyLoaded<ContentFile>(null) });

            AssertAccepted();
        }

        [Test]
        public void should_accept_an_upgrade_of_every_file()
        {
            GivenExistingFile(Language.Spanish);
            GivenExistingFile();

            AssertAccepted();
        }

        [Test]
        public void should_reject_if_one_file_is_not_improved()
        {
            GivenExistingFile(Language.Spanish);
            GivenExistingFile(Language.English);

            AssertRejected(ImportRejectionReason.NotPreferred);
        }

        [Test]
        public void should_reject_if_the_file_is_the_best()
        {
            GivenExistingFile(Language.French);

            AssertRejected(ImportRejectionReason.NotPreferred);
        }

        [Test]
        public void should_reject_a_better_quality_without_better_criteria()
        {
            GivenExistingFile(Language.English);
            _localContent.Contents.Single().ContentFile.Value.Quality = new QualityModel(Quality.SDTV);
            _localContent.Quality = new QualityModel(Quality.Bluray1080p);

            AssertRejected(ImportRejectionReason.NotPreferred);
        }

        [Test]
        public void should_reject_if_the_profile_does_not_allow_upgrades()
        {
            _platform.PreferenceProfile.UpgradeAllowed = false;
            GivenExistingFile(Language.Spanish);

            AssertRejected(ImportRejectionReason.UpgradesNotAllowed);
        }

        [TestCase(ReleaseSourceType.Rss)]
        [TestCase(ReleaseSourceType.Search)]
        [TestCase(ReleaseSourceType.UserInvokedSearch)]
        public void should_not_replace_a_file_of_unknown_release_after_an_automatic_grab(ReleaseSourceType source)
        {
            GivenGrabbed(source);
            GivenExistingFile((ReleaseCriteria)null);

            AssertRejected(ImportRejectionReason.ExistingFileUnknownCriteria);
        }

        [Test]
        public void should_not_replace_a_file_with_one_of_unknown_release()
        {
            _localContent.Criteria = null;
            GivenExistingFile(Language.Spanish);

            AssertRejected(ImportRejectionReason.NotPreferred);
        }

        [Test]
        public void should_accept_a_release_picked_by_the_user_over_a_file_of_unknown_release()
        {
            GivenGrabbed(ReleaseSourceType.InteractiveSearch);
            GivenExistingFile((ReleaseCriteria)null);

            AssertAccepted();
        }

        [Test]
        public void should_accept_an_equal_release_picked_by_the_user()
        {
            GivenGrabbed(ReleaseSourceType.InteractiveSearch);
            GivenExistingFile(Language.English);

            AssertAccepted();
        }

        [Test]
        public void should_reject_a_worse_release_picked_by_the_user()
        {
            GivenGrabbed(ReleaseSourceType.InteractiveSearch);
            GivenExistingFile(Language.French);

            AssertRejected(ImportRejectionReason.NotPreferred);
        }
    }
}
