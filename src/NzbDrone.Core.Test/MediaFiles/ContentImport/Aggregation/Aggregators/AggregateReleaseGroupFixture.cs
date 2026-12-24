using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateReleaseGroupFixture : CoreTest<AggregateReleaseGroup>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew().Build();
        }

        [Test]
        public void should_not_use_downloadclient_for_full_port()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Wizzy");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Game.Title.S01.WEB-DL-Viva");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_not_use_folder_for_full_port()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01.WEB-DL-Drone");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_prefer_downloadclient()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Drone");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Viva");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Viva");
        }

        [Test]
        public void should_prefer_folder()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Drone");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Drone");
        }

        [Test]
        public void should_fallback_to_file()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Game.Title.S01E01.WEB-DL");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Wizzy");
        }
    }
}
