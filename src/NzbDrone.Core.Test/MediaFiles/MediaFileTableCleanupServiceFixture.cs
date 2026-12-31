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
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _contents = Builder<Content>.CreateListOfSize(10)
                  .Build()
                  .ToList();

            _folder = @"C:\Test\pc".AsOsAgnostic();
            GivenPlatformFolders(_folder);

            _game = Builder<Game>.CreateNew()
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
                .All()
                .With(c => c.PlatformId = 1)
                .Build();

            GivenContentFiles(contentFiles);

            Subject.Clean(_game);

            Mocker.GetMock<IContentService>().Verify(c => c.UpdateContent(It.IsAny<Content>()), Times.Never());
        }

        [Test]
        public void should_delete_non_existent_files()
        {
            var contentFiles = Builder<ContentFile>.CreateListOfSize(10)
                .All()
                .With(c => c.PlatformId = 1)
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
            var path = Path.Combine(_folder, "Hades");

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(path, true)).Returns(Enumerable.Repeat("hades.exe", fileCount));

            GivenContentFiles([new ContentFile { Id = _contents.First().ContentFileId, PlatformId = 1, IsFolder = true, RelativePath = "Hades" }]);

            Subject.Clean(_game);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(c => c.Delete(It.IsAny<ContentFile>(), DeleteMediaFileReason.MissingFromDisk), Times.Exactly(deleted ? 1 : 0));
        }

        [Test]
        public void should_delete_files_that_dont_belong_to_any_contents()
        {
            var contentFiles = Builder<ContentFile>.CreateListOfSize(10)
                                .All()
                                .With(c => c.PlatformId = 1)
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
                                .All()
                                .With(c => c.PlatformId = 1)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenContentFiles(contentFiles);

            Subject.Clean(_game);

            Mocker.GetMock<IContentService>().Verify(c => c.UpdateContent(It.IsAny<Content>()), Times.Never());
        }

        // Its disk is unplugged, its folder is not set any more, or its row names nothing in that folder
        [TestCase(1, DELETED_PATH)]
        [TestCase(2, DELETED_PATH)]
        [TestCase(1, "")]
        [TestCase(1, "..")]
        public void should_keep_a_file_when_nothing_tells_that_it_is_missing(int platformId, string relativePath)
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_folder)).Returns(false);

            GivenContentFiles([new ContentFile { Id = 1, PlatformId = platformId, RelativePath = relativePath }]);

            Subject.Clean(_game);

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.IsAny<ContentFile>(), It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }
    }
}
