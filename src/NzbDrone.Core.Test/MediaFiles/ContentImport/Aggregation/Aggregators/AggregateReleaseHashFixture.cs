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
    public class AggregateReleaseHashFixture : CoreTest<AggregateReleaseHash>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew().Build();
        }

        [Test]
        public void should_prefer_file()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 (1280x720 10bit AAC) [ABCDEF01]");
            var folderContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 [12345678]");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 (1280x720 10bit AAC) [ABCD1234]");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseHash.Should().Be("ABCDEF01");
        }

        [Test]
        public void should_fallback_to_downloadclient()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 (1280x720 10bit AAC)");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 (1280x720 10bit AAC) [ABCD1234]");
            var folderContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 [12345678]");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseHash.Should().Be("ABCD1234");
        }

        [Test]
        public void should_fallback_to_folder()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 (1280x720 10bit AAC)");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 (1280x720 10bit AAC)");
            var folderContentInfo = Parser.Parser.ParseTitle("[DHD] Game Title! - S01E08 [12345678]");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Game.Title.S01\Game.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _game
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseHash.Should().Be("12345678");
        }
    }
}
