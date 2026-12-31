using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators.Augmenters.Language;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateLanguageFixture : CoreTest<AggregateLanguage>
    {
        private LocalContent _localContent;
        private Game _game;
        private string _simpleReleaseTitle = "Game.Title.S01E01.xyz-RlsGroup";

        [SetUp]
        public void Setup()
        {
            var contents = Builder<Content>.CreateListOfSize(1)
                                           .BuildList();

            _game = Builder<Game>.CreateNew()
                       .With(m => m.OriginalLanguage = Language.English)
                       .Build();

            _localContent = Builder<LocalContent>.CreateNew()
                                                 .With(l => l.DownloadClientContentInfo = null)
                                                 .With(l => l.FolderContentInfo = null)
                                                 .With(l => l.FileContentInfo = null)
                                                 .With(l => l.Contents = contents)
                                                 .With(l => l.Game = _game)
                                                 .Build();
        }

        private void GivenAugmenters(List<Language> fileNameLanguages, List<Language> folderNameLanguages, List<Language> clientLanguages, List<Language> mediaInfoLanguages)
        {
            var fileNameAugmenter = new Mock<IAugmentLanguage>();
            var folderNameAugmenter = new Mock<IAugmentLanguage>();
            var clientInfoAugmenter = new Mock<IAugmentLanguage>();
            var mediaInfoAugmenter = new Mock<IAugmentLanguage>();

            fileNameAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(fileNameLanguages, Confidence.Filename));

            folderNameAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(folderNameLanguages, Confidence.Foldername));

            clientInfoAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(clientLanguages, Confidence.DownloadClientItem));

            mediaInfoAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(mediaInfoLanguages, Confidence.MediaInfo));

            var mocks = new List<Mock<IAugmentLanguage>> { fileNameAugmenter, folderNameAugmenter, clientInfoAugmenter, mediaInfoAugmenter };

            Mocker.SetConstant<IEnumerable<IAugmentLanguage>>(mocks.Select(c => c.Object));
        }

        private ParsedContentInfo GetParsedContentInfo(List<Language> languages, string releaseTitle)
        {
            return new ParsedContentInfo
                   {
                       Criteria = new ReleaseCriteria { Languages = languages },
                       ReleaseTitle = releaseTitle
                   };
        }

        [Test]
        public void should_return_default_if_no_info_is_known()
        {
            var result = Subject.Aggregate(_localContent, null);

            result.Languages.Should().Contain(_game.OriginalLanguage);
        }

        [Test]
        public void should_return_file_language_when_only_file_info_is_known()
        {
            _localContent.FileContentInfo = GetParsedContentInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                null,
                null,
                null);

            Subject.Aggregate(_localContent, null).Languages.Should().Equal(_localContent.FileContentInfo.Criteria.Languages);
        }

        [Test]
        public void should_return_folder_language_when_folder_info_is_known()
        {
            _localContent.FolderContentInfo = GetParsedContentInfo(new List<Language> { Language.German }, _simpleReleaseTitle);
            _localContent.FileContentInfo = GetParsedContentInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                new List<Language> { Language.German },
                null,
                null);

            Subject.Aggregate(_localContent, null).Languages.Should().Equal(_localContent.FolderContentInfo.Criteria.Languages);
        }

        [Test]
        public void should_return_download_client_item_language_when_download_client_item_info_is_known()
        {
            _localContent.DownloadClientContentInfo = GetParsedContentInfo(new List<Language> { Language.Spanish }, _simpleReleaseTitle);
            _localContent.FolderContentInfo = GetParsedContentInfo(new List<Language> { Language.German }, _simpleReleaseTitle);
            _localContent.FileContentInfo = GetParsedContentInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                new List<Language> { Language.German },
                new List<Language> { Language.Spanish },
                null);

            Subject.Aggregate(_localContent, null).Languages.Should().Equal(_localContent.DownloadClientContentInfo.Criteria.Languages);
        }

        [Test]
        public void should_return_file_language_when_file_language_is_higher_than_others()
        {
            _localContent.DownloadClientContentInfo = GetParsedContentInfo(new List<Language> { Language.Unknown }, _simpleReleaseTitle);
            _localContent.FolderContentInfo = GetParsedContentInfo(new List<Language> { Language.Unknown }, _simpleReleaseTitle);
            _localContent.FileContentInfo = GetParsedContentInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                new List<Language> { Language.Unknown },
                new List<Language> { Language.Unknown },
                null);

            Subject.Aggregate(_localContent, null).Languages.Should().Contain(_localContent.FileContentInfo.Criteria.Languages);
        }

        [Test]
        public void should_return_multi_language()
        {
            GivenAugmenters(new List<Language> { Language.Unknown },
                            new List<Language> { Language.French, Language.German },
                            new List<Language> { Language.Unknown },
                            null);

            Subject.Aggregate(_localContent, null).Languages.Should().Equal(new List<Language> { Language.French, Language.German });
        }

        [Test]
        public void should_use_mediainfo_over_others()
        {
            GivenAugmenters(new List<Language> { Language.Unknown },
                            new List<Language> { Language.French, Language.German },
                            new List<Language> { Language.Unknown },
                            new List<Language> { Language.Japanese, Language.English });

            Subject.Aggregate(_localContent, null).Languages.Should().Equal(new List<Language> { Language.Japanese, Language.English });
        }

        [Test]
        public void should_return_english_if_parsed_language_is_in_content_title_and_release_title_contains_content_title()
        {
            _localContent.Contents.First().Title = "The Swedish Job";
            _localContent.FileContentInfo = GetParsedContentInfo(new List<Language> { Language.Swedish }, "Game.Title.S01E01.The.Swedish.Job.720p.WEB-DL-RlsGrp");

            GivenAugmenters(new List<Language> { },
                            null,
                            null,
                            null);

            Subject.Aggregate(_localContent, null).Languages.Should().Contain(Language.English);
        }

        [Test]
        public void should_return_parsed_if_parsed_language_is_not_content_title_and_release_title_contains_content_title()
        {
            _localContent.Contents.First().Title = "The Swedish Job";
            _localContent.FileContentInfo = GetParsedContentInfo(new List<Language> { Language.French }, "Game.Title.S01E01.The.Swedish.Job.720p.WEB-DL-RlsGrp");

            GivenAugmenters(new List<Language> { Language.French },
                null,
                null,
                null);

            Subject.Aggregate(_localContent, null).Languages.Should().Contain(_localContent.FileContentInfo.Criteria.Languages);
        }
    }
}
