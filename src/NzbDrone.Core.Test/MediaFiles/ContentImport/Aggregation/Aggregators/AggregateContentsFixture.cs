using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AugmentContentsFixture : CoreTest<AggregateContents>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew().Build();

            var augmenters = new List<Mock<IAggregateLocalContent>>
                             {
                                 new Mock<IAggregateLocalContent>()
                             };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(It.IsAny<ParsedContentInfo>(), _game, It.IsAny<bool>(), null))
                  .Returns(Builder<Content>.CreateListOfSize(1).BuildList());

            Mocker.SetConstant(augmenters.Select(c => c.Object));
        }

        [Test]
        public void should_not_use_folder_for_full_port()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01");
            var localContent = new LocalContent
                               {
                                   FileContentInfo = fileContentInfo,
                                   FolderContentInfo = folderContentInfo,
                                   Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.mkv".AsOsAgnostic(),
                                   Game = _game
                               };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _game, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_file_for_multi_port_folder_and_download_client_item()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S02E03");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01-S03");
            var localContent = new LocalContent
                               {
                                   FileContentInfo = fileContentInfo,
                                   FolderContentInfo = folderContentInfo,
                                   DownloadClientContentInfo = folderContentInfo,
                                   Path = @"C:\Test\Unsorted TV\Game.Title.S01-S03\Game.Title.S02E03.mkv".AsOsAgnostic(),
                                   Game = _game
                               };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _game, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_when_it_contains_more_than_one_valid_video_file()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.mkv".AsOsAgnostic(),
                Game = _game,
                OtherVideoFiles = true
            };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _game, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_name_if_file_name_is_scene_name()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01E01\Game.Title.S01E01.720p.HDTV-Sonarr.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(fileContentInfo, _game, localContent.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_folder_when_only_one_video_file()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01E01\Game.Title.S01E01.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetContents(folderContentInfo, _game, localContent.SceneSource, null), Times.Once());
        }
    }
}
