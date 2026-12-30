using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateContentsFixture : CoreTest<AggregateContents>
    {
        private readonly ParsedContentInfo _download = new() { ReleaseTitle = "download" };
        private readonly ParsedContentInfo _folder = new() { ReleaseTitle = "folder" };
        private readonly ParsedContentInfo _file = new() { ReleaseTitle = "file" };

        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _localContent = new LocalContent
            {
                Game = new Game { Id = 1 },
                DownloadClientContentInfo = _download,
                FolderContentInfo = _folder,
                FileContentInfo = _file
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(It.IsAny<ParsedContentInfo>(), _localContent.Game, null))
                  .Returns([]);
        }

        private Content GivenContent(ParsedContentInfo parsedContentInfo, int id)
        {
            var content = new Content { Id = id };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(parsedContentInfo, _localContent.Game, null))
                  .Returns([content]);

            return content;
        }

        private Content GivenGrabbedContent()
        {
            var content = new Content { Id = 4 };

            _localContent.Release = new GrabbedReleaseInfo([new ContentHistory { ContentId = content.Id }]);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContents(It.Is<IEnumerable<int>>(ids => ids.Single() == content.Id)))
                  .Returns([content]);

            return content;
        }

        [Test]
        public void should_use_the_name_of_the_download_first()
        {
            var content = GivenContent(_download, 1);
            GivenContent(_folder, 2);
            GivenContent(_file, 3);

            Subject.Aggregate(_localContent, null).Contents.Should().Equal(content);
        }

        [Test]
        public void should_use_the_name_of_the_folder_before_the_one_of_the_file()
        {
            var content = GivenContent(_folder, 2);
            GivenContent(_file, 3);

            Subject.Aggregate(_localContent, null).Contents.Should().Equal(content);
        }

        [Test]
        public void should_use_the_name_of_the_file_last()
        {
            _localContent.DownloadClientContentInfo = null;
            _localContent.FolderContentInfo = null;

            var content = GivenContent(_file, 3);
            GivenGrabbedContent();

            Subject.Aggregate(_localContent, null).Contents.Should().Equal(content);
        }

        [Test]
        public void should_use_the_grabbed_contents_when_no_name_says_the_platform()
        {
            var content = GivenGrabbedContent();

            Subject.Aggregate(_localContent, null).Contents.Should().Equal(content);
        }

        [Test]
        public void should_have_no_contents_when_nothing_says_the_platform()
        {
            Subject.Aggregate(_localContent, null).Contents.Should().BeEmpty();
        }
    }
}
