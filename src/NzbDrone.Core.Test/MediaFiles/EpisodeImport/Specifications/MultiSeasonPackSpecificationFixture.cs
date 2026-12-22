using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.EpisodeImport;
using NzbDrone.Core.MediaFiles.EpisodeImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport.Specifications
{
    [TestFixture]
    public class MultiSeasonPackSpecificationFixture : CoreTest<MultiSeasonPackSpecification>
    {
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _localContent = new LocalContent
            {
                Path = @"C:\Test\Series.Title.S01-S03\Series.Title.S02E05.mkv".AsOsAgnostic(),
                Game = Builder<Game>.CreateNew().Build(),
                DownloadClientContentInfo = Parser.Parser.ParseTitle("Series.Title.S01-S03.1080p.BluRay.x264-RlsGrp"),
                FileContentInfo = Parser.Parser.ParseTitle("Series.Title.S02E05.1080p.BluRay.x264-RlsGrp")
            };
        }

        private void GivenFileName(string fileName)
        {
            _localContent.FileContentInfo = Parser.Parser.ParseTitle(fileName);
        }

        [Test]
        public void should_accept_if_download_is_not_multi_season()
        {
            _localContent.DownloadClientContentInfo = Parser.Parser.ParseTitle("Series.Title.S01.1080p.BluRay.x264-RlsGrp");
            _localContent.FileContentInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_file_has_season_number()
        {
            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_existing_file()
        {
            _localContent.ExistingFile = true;
            _localContent.FileContentInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_file_could_not_be_parsed()
        {
            _localContent.FileContentInfo = null;

            var result = Subject.IsSatisfiedBy(_localContent, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiSeason);
        }

        [Test]
        public void should_reject_if_folder_is_multi_season_and_file_has_no_season()
        {
            _localContent.DownloadClientContentInfo = null;
            _localContent.FolderContentInfo = Parser.Parser.ParseTitle("Series.Title.S01-S03.1080p.BluRay.x264-RlsGrp");
            GivenFileName("Series.Title.E05.1080p.BluRay.x264-RlsGrp");

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_if_file_season_was_assumed_for_mini_series()
        {
            GivenFileName("Series.Title.E05.1080p.BluRay.x264-RlsGrp");

            _localContent.FileContentInfo.HasDefaultPlatform.Should().BeTrue();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }
    }
}
