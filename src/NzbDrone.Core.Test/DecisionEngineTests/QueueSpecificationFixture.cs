using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class QueueSpecificationFixture : CoreTest<QueueSpecification>
    {
        private Game _game;
        private Content _content;
        private RemoteContent _remoteContent;

        private Game _otherGame;
        private Content _otherContent;

        private ReleaseInfo _releaseInfo;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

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

        private void GivenEmptyQueue()
        {
            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(new List<Queue.Queue>());
        }

        private void GivenQueueFormats(List<CustomFormat> formats)
        {
            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteContent>(), It.IsAny<long>()))
                  .Returns(formats);
        }

        private void GivenQueue(IEnumerable<RemoteContent> remoteContents, TrackedDownloadState trackedDownloadState = TrackedDownloadState.Downloading)
        {
            var queue = remoteContents.Select(remoteContent => new Queue.Queue
            {
                RemoteContent = remoteContent,
                TrackedDownloadState = trackedDownloadState
            });

            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(queue.ToList());
        }

        [Test]
        public void should_return_true_when_queue_is_empty()
        {
            GivenEmptyQueue();
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_game_doesnt_match()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _otherGame)
                                                      .With(r => r.Contents = new List<Content> { _content })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_everything_is_the_same()
        {
            _game.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                .With(r => r.Game = _game)
                .With(r => r.Contents = new List<Content> { _content })
                .With(r => r.ParsedContentInfo = new ParsedContentInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } }
                })
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .With(r => r.Release = _releaseInfo)
                .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_quality_in_queue_is_lower()
        {
            _game.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.SDTV),
                                                                                           Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } }
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_quality_in_queue_is_lower_but_language_is_higher()
        {
            _game.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                      {
                                                          Quality = new QualityModel(Quality.SDTV),
                                                          Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_content_doesnt_match()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _otherContent })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.DVD)
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_qualities_are_the_same_and_languages_are_the_same_with_higher_custom_format_score()
        {
            _remoteContent.CustomFormats = new List<CustomFormat> { new CustomFormat("My Format", new ResolutionSpecification { Value = (int)Resolution.R1080p }) { Id = 1 } };

            var lowFormat = new List<CustomFormat> { new CustomFormat("Bad Format", new ResolutionSpecification { Value = (int)Resolution.R1080p }) { Id = 2 } };

            CustomFormatsTestHelpers.GivenCustomFormats(_remoteContent.CustomFormats.First(), lowFormat.First());

            _game.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("My Format");

            GivenQueueFormats(lowFormat);

            var remoteContent = Builder<RemoteContent>.CreateNew()
                .With(r => r.Game = _game)
                .With(r => r.Contents = new List<Content> { _content })
                .With(r => r.ParsedContentInfo = new ParsedContentInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } },
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = lowFormat)
                .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_qualities_are_the_same_and_languages_are_the_same()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.DVD),
                                                                                           Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } },
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_in_queue_is_better()
        {
            _game.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.HDTV720p),
                                                                                           Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_matching_multi_content_is_in_queue()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content, _otherContent })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_content_has_one_content_in_queue()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteContent.Contents.Add(_otherContent);

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_content_is_already_in_queue()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content, _otherContent })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteContent.Contents.Add(_otherContent);

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_content_has_two_contents_in_queue()
        {
            var remoteContents = Builder<RemoteContent>.CreateListOfSize(2)
                                                       .All()
                                                       .With(r => r.Game = _game)
                                                       .With(r => r.CustomFormats = new List<CustomFormat>())
                                                       .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                                                        {
                                                                                            Quality =
                                                                                                new QualityModel(
                                                                                                Quality.HDTV720p),
                                                                                            Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                                                                                        })
                                                       .With(r => r.Release = _releaseInfo)
                                                       .TheFirst(1)
                                                       .With(r => r.Contents = new List<Content> { _content })
                                                       .TheNext(1)
                                                       .With(r => r.Contents = new List<Content> { _otherContent })
                                                       .Build();

            _remoteContent.Contents.Add(_otherContent);
            GivenQueue(remoteContents);
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_quality_in_queue_meets_cutoff()
        {
            _game.QualityProfile.Value.Cutoff = _remoteContent.ParsedContentInfo.Quality.Quality.Id;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Game = _game)
                                                      .With(r => r.Contents = new List<Content> { _content })
                                                      .With(r => r.ParsedContentInfo = new ParsedContentInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_are_the_same_language_is_better_and_upgrade_allowed_is_false_for_language_profile()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                .With(r => r.Game = _game)
                .With(r => r.Contents = new List<Content> { _content })
                .With(r => r.ParsedContentInfo = new ParsedContentInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_is_better_languages_are_the_same_and_upgrade_allowed_is_false_for_quality_profile()
        {
            _game.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;
            _game.QualityProfile.Value.UpgradeAllowed = false;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                .With(r => r.Game = _game)
                .With(r => r.Contents = new List<Content> { _content })
                .With(r => r.ParsedContentInfo = new ParsedContentInfo
                {
                    Quality = new QualityModel(Quality.Bluray1080p),
                    Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_everything_is_the_same_for_failed_pending()
        {
            _game.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                .With(r => r.Game = _game)
                .With(r => r.Contents = new List<Content> { _content })
                .With(r => r.ParsedContentInfo = new ParsedContentInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.Spanish } }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteContent> { remoteContent }, TrackedDownloadState.FailedPending);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_same_quality_non_proper_in_queue_and_download_propers_is_do_not_upgrade()
        {
            _remoteContent.ParsedContentInfo.Quality = new QualityModel(Quality.HDTV720p, new Revision(2));
            _game.QualityProfile.Value.Cutoff = _remoteContent.ParsedContentInfo.Quality.Quality.Id;

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteContent = Builder<RemoteContent>.CreateNew()
                .With(r => r.Game = _game)
                .With(r => r.Contents = new List<Content> { _content })
                .With(r => r.ParsedContentInfo = new ParsedContentInfo
                {
                    Quality = new QualityModel(Quality.HDTV720p),
                    Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteContent> { remoteContent });

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }
    }
}
