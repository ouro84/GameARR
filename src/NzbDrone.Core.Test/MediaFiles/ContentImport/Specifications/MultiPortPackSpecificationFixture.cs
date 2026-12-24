using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Specifications
{
    [TestFixture]
    public class MultiPortPackSpecificationFixture : CoreTest<MultiPortPackSpecification>
    {
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _localContent = new LocalContent
            {
                Path = @"C:\Test\Game.Title.S01-S03\Game.Title.S02E05.mkv".AsOsAgnostic(),
                Game = Builder<Game>.CreateNew().Build(),
                DownloadClientContentInfo = Parser.Parser.ParseTitle("Game.Title.S01-S03.1080p.BluRay.x264-RlsGrp"),
                FileContentInfo = Parser.Parser.ParseTitle("Game.Title.S02E05.1080p.BluRay.x264-RlsGrp")
            };
        }

        private void GivenFileName(string fileName)
        {
            _localContent.FileContentInfo = Parser.Parser.ParseTitle(fileName);
        }

        [Test]
        public void should_accept_if_download_is_not_multi_port()
        {
            _localContent.DownloadClientContentInfo = Parser.Parser.ParseTitle("Game.Title.S01.1080p.BluRay.x264-RlsGrp");
            _localContent.FileContentInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_file_has_platform_id()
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
            result.Reason.Should().Be(ImportRejectionReason.MultiPort);
        }

        [Test]
        public void should_reject_if_folder_is_multi_port_and_file_has_no_port()
        {
            _localContent.DownloadClientContentInfo = null;
            _localContent.FolderContentInfo = Parser.Parser.ParseTitle("Game.Title.S01-S03.1080p.BluRay.x264-RlsGrp");
            GivenFileName("Game.Title.E05.1080p.BluRay.x264-RlsGrp");

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_if_file_port_was_assumed()
        {
            GivenFileName("Game.Title.E05.1080p.BluRay.x264-RlsGrp");

            _localContent.FileContentInfo.HasDefaultPlatform.Should().BeTrue();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }
    }
}
