using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Crypto;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemovePendingFixture : CoreTest<PendingReleaseService>
    {
        private List<PendingRelease> _pending;
        private Content _content;

        [SetUp]
        public void Setup()
        {
            _pending = new List<PendingRelease>();

            _content = Builder<Content>.CreateNew()
                                       .Build();

            Mocker.GetMock<IPendingReleaseRepository>()
                 .Setup(s => s.AllByGameId(It.IsAny<int>()))
                 .Returns(_pending);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_pending);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(It.IsAny<int>()))
                  .Returns(new Game());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGames(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Game> { new Game() });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<Game>()))
                  .Returns(new RemoteContent { Contents = new List<Content> { _content } });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(It.IsAny<ParsedContentInfo>(), It.IsAny<Game>(), null))
                  .Returns(new List<Content> { _content });
        }

        private void AddPending(int id, string platformKey)
        {
            _pending.Add(new PendingRelease
             {
                 Id = id,
                 Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO",
                 ParsedContentInfo = new ParsedContentInfo { PlatformKey = platformKey },
                 Release = Builder<ReleaseInfo>.CreateNew().Build()
             });
        }

        private void InitializeReleases()
        {
            Subject.Handle(new ApplicationStartedEvent());
        }

        [Test]
        public void should_remove_same_release()
        {
            AddPending(id: 1, platformKey: "ps2");

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_not_remove_different_port()
        {
            AddPending(id: 1, platformKey: "ps2");
            AddPending(id: 2, platformKey: "ps2");
            AddPending(id: 3, platformKey: "switch");
            AddPending(id: 4, platformKey: "switch");

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1, 2);
        }

        private void AssertRemoved(params int[] ids)
        {
            Mocker.GetMock<IPendingReleaseRepository>().Verify(c => c.DeleteMany(It.Is<IEnumerable<int>>(s => s.SequenceEqual(ids))));

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }
    }
}
