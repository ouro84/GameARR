using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class PendingSpecificationFixture : CoreTest<PendingSpecification>
    {
        private Game _game;
        private Content _content;
        private RemoteContent _remoteContent;

        private Game _otherGame;
        private Content _otherContent;

        private ReleaseInfo _releaseInfo;
        private ReleaseDecisionInformation _information = new(false, null);

        [SetUp]
        public void Setup()
        {
            CustomFormatsTestHelpers.GivenCustomFormats();

            _game = Builder<Game>.CreateNew()
                                     .With(e => e.QualityProfile = new QualityProfile
                                                                {
                                                                    UpgradeAllowed = true,
                                                                    Items = Qualities.QualityFixture.GetDefaultQualities(),
                                                                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(),
                                                                    MinFormatScore = 0
                                                                })
                                     .Build();

            _content = Builder<Content>.CreateNew()
                                       .With(e => e.GameId = _game.Id)
                                       .Build();

            _otherGame = Builder<Game>.CreateNew()
                                          .With(s => s.Id = 2)
                                          .Build();

            _otherContent = Builder<Content>.CreateNew()
                                            .With(e => e.GameId = _otherGame.Id)
                                            .With(e => e.Id = 2)
                                            .With(e => e.PlatformId = 2)
                                            .With(e => e.ContentNumber = 2)
                                            .Build();

            _releaseInfo = Builder<ReleaseInfo>.CreateNew()
                                               .Build();

            _remoteContent = Builder<RemoteContent>.CreateNew()
                                                   .With(r => r.Game = _game)
                                                   .With(r => r.Contents = new List<Content> { _content })
                                                   .With(r => r.ParsedContentInfo = new ParsedContentInfo { Quality = new QualityModel(Quality.DVD), Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } } })
                                                   .With(r => r.CustomFormats = new List<CustomFormat>())
                                                   .Build();

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteContent>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());
        }

        private void GivenEmptyPendingQueue()
        {
            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>());
        }

        private void GivenPendingQueue(IEnumerable<RemoteContent> remoteContents)
        {
            var queue = remoteContents.Select(remoteContent => new Queue.Queue
            {
                RemoteContent = remoteContent
            });

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(queue.ToList());
        }

        [Test]
        public void should_return_true_when_pending_queue_is_empty()
        {
            GivenEmptyPendingQueue();

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }

        [Test]
        public void should_return_true_when_not_pushed_release()
        {
            _remoteContent.ReleaseSource = ReleaseSourceType.Rss;

            GivenEmptyPendingQueue();

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Never);
        }

        [Test]
        public void should_return_true_when_game_and_content_is_not_pending()
        {
            GivenEmptyPendingQueue();

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>
                {
                    new()
                    {
                        RemoteContent = new RemoteContent
                        {
                            Game = _otherGame,
                            Contents = new List<Content> { _otherContent }
                        }
                    }
                });

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }

        [Test]
        public void should_return_true_when_content_is_not_pending()
        {
            GivenEmptyPendingQueue();

            _otherContent.GameId = _game.Id;

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>
                {
                    new()
                    {
                        RemoteContent = new RemoteContent
                        {
                            Game = _game,
                            Contents = new List<Content> { _otherContent }
                        }
                    }
                });

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }

        [Test]
        public void should_return_false_when_content_is_pending()
        {
            GivenEmptyPendingQueue();

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>
                {
                    new()
                    {
                        RemoteContent = new RemoteContent
                        {
                            Game = _game,
                            Contents = new List<Content> { _content }
                        }
                    }
                });

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeFalse();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }
    }
}
