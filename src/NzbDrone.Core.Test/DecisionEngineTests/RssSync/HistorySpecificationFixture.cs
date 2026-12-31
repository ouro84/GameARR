using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.History;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class HistorySpecificationFixture : CoreTest<HistorySpecification>
    {
        private const int FIRST_CONTENT_ID = 1;
        private const int SECOND_CONTENT_ID = 2;

        private RemoteContent _remoteContent;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IUpgradableSpecification>(Mocker.Resolve<UpgradableSpecification>());

            _remoteContent = new RemoteContent
            {
                Game = new Game(),
                Platform = PreferenceProfileTestHelpers.GetPlatform(),
                ParsedContentInfo = new ParsedContentInfo { Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English) },
                Contents = new List<Content> { new Content { Id = FIRST_CONTENT_ID }, new Content { Id = SECOND_CONTENT_ID } }
            };

            GivenCompletedDownloadHandling(true);
        }

        private void GivenCompletedDownloadHandling(bool enabled)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EnableCompletedDownloadHandling).Returns(enabled);
        }

        private void GivenMostRecent(int contentId, ReleaseCriteria criteria, int hoursAgo = 1, ContentHistoryEventType eventType = ContentHistoryEventType.Grabbed)
        {
            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.MostRecentForContent(contentId))
                  .Returns(new ContentHistory { Criteria = criteria, Date = DateTime.UtcNow.AddHours(-hoursAgo), EventType = eventType });
        }

        private void GivenMostRecent(int contentId, Language language, int hoursAgo = 1, ContentHistoryEventType eventType = ContentHistoryEventType.Grabbed)
        {
            GivenMostRecent(contentId, PreferenceProfileTestHelpers.GetCriteria(language), hoursAgo, eventType);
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
        public void should_accept_if_it_is_a_search()
        {
            GivenMostRecent(FIRST_CONTENT_ID, Language.French);

            Subject.IsSatisfiedBy(_remoteContent, new ReleaseDecisionInformation(false, new PortSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_there_is_no_history()
        {
            Mocker.GetMock<IHistoryService>().Setup(s => s.MostRecentForContent(It.IsAny<int>())).Returns((ContentHistory)null);

            AssertAccepted();
        }

        [Test]
        public void should_accept_if_latest_history_item_is_not_grabbed()
        {
            GivenMostRecent(FIRST_CONTENT_ID, Language.French, eventType: ContentHistoryEventType.DownloadFailed);

            AssertAccepted();
        }

        [Test]
        public void should_accept_if_latest_grab_is_older_than_twelve_hours()
        {
            GivenMostRecent(FIRST_CONTENT_ID, Language.French, 13);

            AssertAccepted();
        }

        [Test]
        public void should_accept_if_release_is_preferred_to_every_recent_grab()
        {
            GivenMostRecent(FIRST_CONTENT_ID, Language.Spanish);
            GivenMostRecent(SECOND_CONTENT_ID, Language.Spanish);

            AssertAccepted();
        }

        [Test]
        public void should_reject_if_only_one_recent_grab_can_be_improved()
        {
            GivenMostRecent(FIRST_CONTENT_ID, Language.Spanish);
            GivenMostRecent(SECOND_CONTENT_ID, Language.English);

            AssertRejected(DownloadRejectionReason.HistoryHigherPreference);
        }

        [Test]
        public void should_reject_if_recent_grab_is_the_best()
        {
            GivenMostRecent(FIRST_CONTENT_ID, Language.French);

            AssertRejected(DownloadRejectionReason.HistoryRecentCutoffMet);
        }

        [Test]
        public void should_reject_if_the_criteria_of_a_recent_grab_are_unknown()
        {
            GivenMostRecent(FIRST_CONTENT_ID, (ReleaseCriteria)null);

            AssertRejected(DownloadRejectionReason.HistoryHigherPreference);
        }

        [Test]
        public void should_reject_if_the_profile_does_not_allow_upgrades()
        {
            _remoteContent.Platform.PreferenceProfile.UpgradeAllowed = false;
            GivenMostRecent(FIRST_CONTENT_ID, Language.Spanish);

            AssertRejected(DownloadRejectionReason.HistoryUpgradesNotAllowed);
        }

        [Test]
        public void should_reject_an_equal_old_grab_if_cdh_is_disabled()
        {
            GivenCompletedDownloadHandling(false);
            GivenMostRecent(FIRST_CONTENT_ID, Language.English, 100);

            AssertRejected(DownloadRejectionReason.HistoryHigherPreference);
        }

        [Test]
        public void should_reject_if_an_old_grab_is_the_best_and_cdh_is_disabled()
        {
            GivenCompletedDownloadHandling(false);
            GivenMostRecent(FIRST_CONTENT_ID, Language.French, 100);

            AssertRejected(DownloadRejectionReason.HistoryCdhDisabledCutoffMet);
        }
    }
}
