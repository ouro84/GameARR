using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.EpisodeImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AugmentEpisodesFixture : CoreTest<AggregateEpisodes>
    {
        private Game _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>.CreateNew().Build();

            var augmenters = new List<Mock<IAggregateLocalEpisode>>
                             {
                                 new Mock<IAggregateLocalEpisode>()
                             };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(It.IsAny<ParsedContentInfo>(), _series, It.IsAny<bool>(), null))
                  .Returns(Builder<Content>.CreateListOfSize(1).BuildList());

            Mocker.SetConstant(augmenters.Select(c => c.Object));
        }

        [Test]
        public void should_not_use_folder_for_full_season()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01");
            var localContent = new LocalContent
                               {
                                   FileContentInfo = fileContentInfo,
                                   FolderContentInfo = folderContentInfo,
                                   Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                                   Game = _series
                               };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _series, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_file_for_multi_season_folder_and_download_client_item()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S02E03");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01-S03");
            var localContent = new LocalContent
                               {
                                   FileContentInfo = fileContentInfo,
                                   FolderContentInfo = folderContentInfo,
                                   DownloadClientContentInfo = folderContentInfo,
                                   Path = @"C:\Test\Unsorted TV\Series.Title.S01-S03\Series.Title.S02E03.mkv".AsOsAgnostic(),
                                   Game = _series
                               };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _series, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_when_it_contains_more_than_one_valid_video_file()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                Game = _series,
                OtherVideoFiles = true
            };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _series, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_name_if_file_name_is_scene_name()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01E01\Series.Title.S01E01.720p.HDTV-Sonarr.mkv".AsOsAgnostic(),
                Game = _series
            };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _series, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_folder_when_only_one_video_file()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01E01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                Game = _series
            };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(folderContentInfo, _series, localContent.SceneSource, null), Times.Once());
        }
    }
}
