using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class QueueSpecificationFixture : CoreTest<QueueSpecification>
    {
        private RemoteContent _remoteContent;
        private List<Queue.Queue> _queue;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IUpgradableSpecification>(Mocker.Resolve<UpgradableSpecification>());

            _remoteContent = GetRemoteContent(1, Language.English, 1);
            _queue = new List<Queue.Queue>();

            Mocker.GetMock<IQueueService>().Setup(s => s.GetQueue()).Returns(_queue);
        }

        private static RemoteContent GetRemoteContent(int gameId, Language language, params int[] contentIds)
        {
            return new RemoteContent
            {
                Game = new Game { Id = gameId },
                Platform = PreferenceProfileTestHelpers.GetPlatform(),
                ParsedContentInfo = new ParsedContentInfo { Criteria = PreferenceProfileTestHelpers.GetCriteria(language) },
                Contents = contentIds.Select(id => new Content { Id = id }).ToList()
            };
        }

        private void GivenQueued(RemoteContent remoteContent, TrackedDownloadState state = TrackedDownloadState.Downloading)
        {
            _queue.Add(new Queue.Queue { RemoteContent = remoteContent, TrackedDownloadState = state });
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
        public void should_accept_when_queue_is_empty()
        {
            AssertAccepted();
        }

        [Test]
        public void should_accept_when_game_does_not_match()
        {
            GivenQueued(GetRemoteContent(2, Language.French, 1));

            AssertAccepted();
        }

        [Test]
        public void should_accept_when_content_does_not_match()
        {
            GivenQueued(GetRemoteContent(1, Language.French, 2));

            AssertAccepted();
        }

        [Test]
        public void should_accept_when_release_is_preferred_to_the_queued_one()
        {
            GivenQueued(GetRemoteContent(1, Language.Spanish, 1));

            AssertAccepted();
        }

        [Test]
        public void should_reject_when_release_is_equal_to_the_queued_one()
        {
            GivenQueued(GetRemoteContent(1, Language.English, 1));

            AssertRejected(DownloadRejectionReason.QueueHigherPreference);
        }

        [Test]
        public void should_reject_when_the_queued_release_is_the_best()
        {
            GivenQueued(GetRemoteContent(1, Language.French, 1));

            AssertRejected(DownloadRejectionReason.QueueCutoffMet);
        }

        [Test]
        public void should_reject_when_the_profile_does_not_allow_upgrades()
        {
            _remoteContent.Platform.PreferenceProfile.UpgradeAllowed = false;
            GivenQueued(GetRemoteContent(1, Language.Spanish, 1));

            AssertRejected(DownloadRejectionReason.QueueUpgradesNotAllowed);
        }

        [Test]
        public void should_reject_when_one_of_the_contents_is_in_a_queued_release()
        {
            _remoteContent = GetRemoteContent(1, Language.English, 1, 2);
            GivenQueued(GetRemoteContent(1, Language.Spanish, 1));
            GivenQueued(GetRemoteContent(1, Language.English, 2, 3));

            AssertRejected(DownloadRejectionReason.QueueHigherPreference);
        }

        [Test]
        public void should_accept_when_the_queued_release_has_failed()
        {
            GivenQueued(GetRemoteContent(1, Language.French, 1), TrackedDownloadState.FailedPending);

            AssertAccepted();
        }
    }
}
