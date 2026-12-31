using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemoveGrabbedFixture : CoreTest<PendingReleaseService>
    {
        private DownloadDecision _temporarilyRejected;
        private Game _game;
        private Content _content;
        private ReleaseInfo _release;
        private ParsedContentInfo _parsedContentInfo;
        private RemoteContent _remoteContent;
        private List<PendingRelease> _heldReleases;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .Build();

            _content = Builder<Content>.CreateNew()
                                       .Build();

            _release = Builder<ReleaseInfo>.CreateNew().Build();

            _parsedContentInfo = Builder<ParsedContentInfo>.CreateNew()
                                                           .With(h => h.Criteria = PreferenceProfileTestHelpers.GetCriteria(Language.English))
                                                           .Build();

            _remoteContent = new RemoteContent();
            _remoteContent.Contents = new List<Content> { _content };
            _remoteContent.Game = _game;
            _remoteContent.ParsedContentInfo = _parsedContentInfo;
            _remoteContent.Release = _release;

            _temporarilyRejected = new DownloadDecision(_remoteContent, new DownloadRejection(DownloadRejectionReason.MinimumAgeDelay, "Temp Rejected", RejectionType.Temporary));

            _heldReleases = new List<PendingRelease>();

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_heldReleases);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.AllByGameId(It.IsAny<int>()))
                  .Returns<int>(i => _heldReleases.Where(v => v.GameId == i).ToList());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(It.IsAny<int>()))
                  .Returns(_game);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGames(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Game> { _game });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<Game>()))
                  .Returns(new RemoteContent { Contents = new List<Content> { _content }, Platform = PreferenceProfileTestHelpers.GetPlatform() });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(It.IsAny<ParsedContentInfo>(), _game, null))
                  .Returns(new List<Content> { _content });

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                  .Setup(s => s.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                  .Returns((List<DownloadDecision> d) => d);
        }

        private void GivenHeldRelease(ReleaseCriteria criteria)
        {
            var parsedContentInfo = _parsedContentInfo.JsonClone();
            parsedContentInfo.Criteria = criteria;

            var heldReleases = Builder<PendingRelease>.CreateListOfSize(1)
                                                   .All()
                                                   .With(h => h.GameId = _game.Id)
                                                   .With(h => h.Release = _release.JsonClone())
                                                   .With(h => h.ParsedContentInfo = parsedContentInfo)
                                                   .Build();

            _heldReleases.AddRange(heldReleases);
        }

        private void InitializeReleases()
        {
            Subject.Handle(new ApplicationStartedEvent());
        }

        [Test]
        public void should_delete_if_the_grabbed_release_is_equal()
        {
            GivenHeldRelease(PreferenceProfileTestHelpers.GetCriteria(Language.English));

            InitializeReleases();
            Subject.Handle(new ContentGrabbedEvent(_remoteContent));

            VerifyDelete();
        }

        [Test]
        public void should_delete_if_the_grabbed_release_is_preferred()
        {
            GivenHeldRelease(PreferenceProfileTestHelpers.GetCriteria(Language.Spanish));

            InitializeReleases();
            Subject.Handle(new ContentGrabbedEvent(_remoteContent));

            VerifyDelete();
        }

        [Test]
        public void should_not_delete_if_the_held_release_is_preferred()
        {
            GivenHeldRelease(PreferenceProfileTestHelpers.GetCriteria(Language.French));

            InitializeReleases();
            Subject.Handle(new ContentGrabbedEvent(_remoteContent));

            VerifyNoDelete();
        }

        private void VerifyDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }

        private void VerifyNoDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Never());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }
    }
}
