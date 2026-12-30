using FizzWare.NBuilder;
using FluentAssertions;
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
    public class AggregateReleaseGroupFixture : CoreTest<AggregateReleaseGroup>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew().Build();
        }

        [Test]
        public void should_prefer_downloadclient()
        {
            var fileContentInfo = GameReleaseParser.Parse("Game.Title-Wizzy");
            var folderContentInfo = GameReleaseParser.Parse("Game.Title-Drone");
            var downloadClientContentInfo = GameReleaseParser.Parse("Game.Title-Viva");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted\Game.Title\game.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Viva");
        }

        [Test]
        public void should_prefer_folder()
        {
            var fileContentInfo = GameReleaseParser.Parse("Game.Title-Wizzy");
            var folderContentInfo = GameReleaseParser.Parse("Game.Title-Drone");
            var downloadClientContentInfo = GameReleaseParser.Parse("Game.Title");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted\Game.Title\game.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Drone");
        }

        [Test]
        public void should_fallback_to_file()
        {
            var fileContentInfo = GameReleaseParser.Parse("Game.Title-Wizzy");
            var folderContentInfo = GameReleaseParser.Parse("Game.Title");
            var downloadClientContentInfo = GameReleaseParser.Parse("Game.Title");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted\Game.Title\game.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Wizzy");
        }
    }
}
