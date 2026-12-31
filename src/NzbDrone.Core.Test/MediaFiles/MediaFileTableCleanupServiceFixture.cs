using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class MediaFileTableCleanupServiceFixture : CoreTest<MediaFileTableCleanupService>
    {
        private const string DELETED_PATH = "ANY FILE WITH THIS PATH IS CONSIDERED DELETED!";
        private List<Content> _contents;
        private Game _game;

        [SetUp]
        public void SetUp()
        {
            _contents = Builder<Content>.CreateListOfSize(10)
                  .Build()
                  .ToList();

            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\TV\Game".AsOsAgnostic())
                                     .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(e => e.FileExists(It.Is<string>(c => !c.Contains(DELETED_PATH))))
                  .Returns(true);

            Mocker.GetMock<IContentService>()
                  .Setup(c => c.GetContentByGame(It.IsAny<int>()))
                  .Returns(_contents);
        }

        private void GivenContentFiles(IEnumerable<ContentFile> contentFiles)
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(c => c.GetFilesByGame(It.IsAny<int>()))
                  .Returns(contentFiles.ToList());
        }

        private void GivenFilesAreNotAttachedToContent()
        {
            _contents.ForEach(e => e.ContentFileId = 0);

            Mocker.GetMock<IContentService>()
                  .Setup(c => c.GetContentByGame(It.IsAny<int>()))
                  .Returns(_contents);
        }

        [Test]
        public void should_skip_files_that_exist_in_disk()
        {
            var contentFiles = Builder<ContentFile>.CreateListOfSize(10)
                .Build();

            GivenContentFiles(contentFiles);

            Subject.Clean(_game);

            Mocker.GetMock<IContentService>().Verify(c => c.UpdateContent(It.IsAny<Content>()), Times.Never());
        }

        [Test]
        public void should_delete_non_existent_files()
        {
            var contentFiles = Builder<ContentFile>.CreateListOfSize(10)
                .Random(2)
                .With(c => c.RelativePath = DELETED_PATH)
                .Build();

            GivenContentFiles(contentFiles);

            Subject.Clean(_game);

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.Is<ContentFile>(e => e.RelativePath == DELETED_PATH), DeleteMediaFileReason.MissingFromDisk), Times.Exactly(2));
        }

        [TestCase(1, false)]
        [TestCase(0, true)]
        public void should_only_keep_the_folder_of_a_game_with_files(int fileCount, bool deleted)
        {
            var path = Path.Combine(_game.Path, "PC", "Hades");

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(path, true)).Returns(Enumerable.Repeat("hades.exe", fileCount));

            GivenContentFiles([new ContentFile { Id = _contents.First().ContentFileId, IsFolder = true, RelativePath = Path.Combine("PC", "Hades") }]);

            Subject.Clean(_game);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(c => c.Delete(It.IsAny<ContentFile>(), DeleteMediaFileReason.MissingFromDisk), Times.Exactly(deleted ? 1 : 0));
        }

        [Test]
        public void should_delete_files_that_dont_belong_to_any_contents()
        {
            var contentFiles = Builder<ContentFile>.CreateListOfSize(10)
                                .Random(10)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenContentFiles(contentFiles);
            GivenFilesAreNotAttachedToContent();

            Subject.Clean(_game);

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.IsAny<ContentFile>(), DeleteMediaFileReason.NoLinkedContents), Times.Exactly(10));
        }

        [Test]
        public void should_unlink_content_when_contentFile_does_not_exist()
        {
            GivenContentFiles(new List<ContentFile>());

            Subject.Clean(_game);

            Mocker.GetMock<IContentService>().Verify(c => c.UpdateContent(It.Is<Content>(e => e.ContentFileId == 0)), Times.Exactly(10));
        }

        [Test]
        public void should_not_update_content_when_contentFile_exists()
        {
            var contentFiles = Builder<ContentFile>.CreateListOfSize(10)
                                .Random(10)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenContentFiles(contentFiles);

            Subject.Clean(_game);

            Mocker.GetMock<IContentService>().Verify(c => c.UpdateContent(It.IsAny<Content>()), Times.Never());
        }
    }
}
