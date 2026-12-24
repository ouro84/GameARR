using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.EpisodeImport;
using NzbDrone.Core.MediaFiles.EpisodeImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport.Specifications
{
    [TestFixture]
    public class UpgradeSpecificationFixture : CoreTest<UpgradeSpecification>
    {
        private Game _series;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>.CreateNew()
                                     .With(e => e.QualityProfile = new QualityProfile
                                        {
                                            Items = Qualities.QualityFixture.GetDefaultQualities(),
                                        })
                                     .Build();

            _localContent = new LocalContent
                                {
                                    Path = @"C:\Test\30 Rock\30.rock.s01e01.avi",
                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                    Languages = new List<Language> { Language.Spanish },
                                    Game = _series
                                };
        }

        [Test]
        public void should_return_true_if_no_existing_contentFile()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 0)
                                                     .With(e => e.ContentFile = null)
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_no_existing_contentFile_for_multi_episodes()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ContentFileId = 0)
                                                     .With(e => e.ContentFile = null)
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upgrade_for_existing_contentFile()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.Spanish }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_language_upgrade_for_existing_contentFile_and_quality_is_same()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_language_upgrade_for_existing_contentFile_and_quality_is_worse()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_upgrade_for_existing_contentFile_for_multi_episodes()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_language_upgrade_for_existing_contentFile_for_multi_episodes_and_quality_is_same()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_language_upgrade_for_existing_contentFile_for_multi_episodes_and_quality_is_worse()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_existing_contentFile()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_existing_contentFile_for_multi_episodes()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_one_existing_contentFile_for_multi_episode()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .TheFirst(1)
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1))
                                                                                }))
                                                     .TheNext(1)
                                                     .With(e => e.ContentFileId = 2)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                                                new ContentFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_a_revision_upgrade_and_prefers_propers()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                         new ContentFile
                                                         {
                                                             Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 2)),
                                                             Languages = new List<Language> { Language.Spanish }
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_downgrade_and_language_downgrade_and_a_quality_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ContentFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteContent>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localContent.Quality = new QualityModel(Quality.Bluray2160p);

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                         new ContentFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p),
                                                             Languages = new List<Language> { Language.French }
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localContent.FileContentInfo = Builder<ParsedContentInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_downgrade_but_a_language_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ContentFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteContent>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                         new ContentFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p),
                                                             Languages = new List<Language> { Language.English }
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localContent.FileContentInfo = Builder<ParsedContentInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_not_a_revision_upgrade_and_does_not_prefer_propers()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                         new ContentFile
                                                         {
                                                             Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 2))
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_comparing_to_a_lower_quality_proper()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                         new ContentFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 2))
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ContentFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteContent>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                         new ContentFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p)
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localContent.FileContentInfo = Builder<ParsedContentInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_has_an_equal_preferred_word_score()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ContentFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteContent>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(
                                                         new ContentFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p)
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localContent.FileContentInfo = Builder<ParsedContentInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_episode_file_is_null()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(null))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upgrade_to_custom_format_score()
        {
            var contentFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var contentFile = new ContentFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _series.QualityProfile.Value.FormatItems = contentFileCustomFormats.Select(c => new ProfileFormatItem
            {
                Format = c,
                Score = 10
            })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(contentFile))
                .Returns(contentFileCustomFormats);

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);
            _localContent.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localContent.CustomFormatScore = 20;

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                .All()
                .With(e => e.ContentFileId = 1)
                .With(e => e.ContentFile = new LazyLoaded<ContentFile>(contentFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_not_upgrade_to_custom_format_score_but_is_upgrade_to_quality()
        {
            var contentFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var contentFile = new ContentFile
            {
                Quality = new QualityModel(Quality.Bluray720p)
            };

            _series.QualityProfile.Value.FormatItems = contentFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(contentFile))
                .Returns(contentFileCustomFormats);

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);
            _localContent.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localContent.CustomFormatScore = 20;

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                .All()
                .With(e => e.ContentFileId = 1)
                .With(e => e.ContentFile = new LazyLoaded<ContentFile>(contentFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_not_upgrade_to_custom_format_score()
        {
            var contentFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var contentFile = new ContentFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _series.QualityProfile.Value.FormatItems = contentFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(contentFile))
                .Returns(contentFileCustomFormats);

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);
            _localContent.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localContent.CustomFormatScore = 20;

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                .All()
                .With(e => e.ContentFileId = 1)
                .With(e => e.ContentFile = new LazyLoaded<ContentFile>(contentFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_and_a_specific_reason_if_not_upgrade_to_custom_format_score_after_local_file_rename_but_was_before()
        {
            var contentFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var contentFile = new ContentFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _series.QualityProfile.Value.FormatItems = contentFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(contentFile))
                .Returns(contentFileCustomFormats);

            _localContent.Quality = new QualityModel(Quality.Bluray1080p);
            _localContent.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localContent.CustomFormatScore = 20;
            _localContent.OriginalFileNameCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localContent.OriginalFileNameCustomFormatScore = 60;

            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                .All()
                .With(e => e.ContentFileId = 1)
                .With(e => e.ContentFile = new LazyLoaded<ContentFile>(contentFile))
                .Build()
                .ToList();

            var result = Subject.IsSatisfiedBy(_localContent, null);
            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.NotCustomFormatUpgradeAfterRename);
        }
    }
}
