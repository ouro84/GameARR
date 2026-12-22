using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.EpisodeImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateReleaseGroupFixture : CoreTest<AggregateReleaseGroup>
    {
        private Game _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>.CreateNew().Build();
        }

        [Test]
        public void should_not_use_downloadclient_for_full_season()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Series.Title.S01.WEB-DL-Viva");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _series
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_not_use_folder_for_full_season()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01.WEB-DL-Drone");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _series
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_prefer_downloadclient()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Drone");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Viva");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _series
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Viva");
        }

        [Test]
        public void should_prefer_folder()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Drone");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Game = _series
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Drone");
        }

        [Test]
        public void should_fallback_to_file()
        {
            var fileContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL");
            var downloadClientContentInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL");
            var localContent = new LocalContent
            {
                FileContentInfo = fileContentInfo,
                FolderContentInfo = folderContentInfo,
                DownloadClientContentInfo = downloadClientContentInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                Game = _series
            };

            Subject.Aggregate(localContent, null);

            localContent.ReleaseGroup.Should().Be("Wizzy");
        }
    }
}
