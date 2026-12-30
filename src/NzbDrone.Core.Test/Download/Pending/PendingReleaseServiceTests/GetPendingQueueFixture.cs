using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class GetPendingQueueFixture : CoreTest<PendingReleaseService>
    {
        private List<PendingRelease> _pending;
        private Dictionary<string, int[]> _contentIds;
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _pending = new List<PendingRelease>();
            _contentIds = new Dictionary<string, int[]>();

            _game = new Game
            {
                Id = 1,
                QualityProfile = new LazyLoaded<QualityProfile>(new QualityProfile { Items = QualityFixture.GetDefaultQualities() })
            };

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_pending);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGames(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Game> { _game });

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile());

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.AllForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new List<DelayProfile> { new DelayProfile() });

            // Every call returns new instances, as the real parsing service does
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<Game>()))
                  .Returns<ParsedContentInfo, Game>((info, _) => new RemoteContent
                  {
                      Contents = _contentIds[info.ReleaseTitle].Select(n => new Content { Id = n }).ToList()
                  });
        }

        private void AddPending(string title, Quality quality, params int[] contentIds)
        {
            _contentIds[title] = contentIds;
            _pending.Add(new PendingRelease
            {
                Id = _pending.Count + 1,
                GameId = _game.Id,
                Title = title,
                ParsedContentInfo = new ParsedContentInfo { ReleaseTitle = title, Quality = new QualityModel(quality) },
                Release = new ReleaseInfo { Title = title, PublishDate = DateTime.UtcNow }
            });
        }

        private List<string> GetQueuedTitles()
        {
            Subject.Handle(new ApplicationStartedEvent());

            return Subject.GetPendingQueue().Select(q => q.Title).ToList();
        }

        [Test]
        public void should_keep_the_best_release_of_the_same_contents()
        {
            AddPending("worse", Quality.HDTV720p, 1, 2);
            AddPending("better", Quality.Bluray720p, 1, 2);

            GetQueuedTitles().Should().Equal("better");
        }

        [Test]
        public void should_ignore_the_order_of_the_contents()
        {
            AddPending("worse", Quality.HDTV720p, 2, 1);
            AddPending("better", Quality.Bluray720p, 1, 2);

            GetQueuedTitles().Should().Equal("better");
        }

        [Test]
        public void should_keep_releases_of_different_contents()
        {
            AddPending("both", Quality.HDTV720p, 1, 2);
            AddPending("first", Quality.HDTV720p, 1);
            AddPending("second", Quality.HDTV720p, 2);

            GetQueuedTitles().Should().BeEquivalentTo("both", "first", "second");
        }
    }
}
