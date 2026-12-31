using System.IO;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    [TestFixture]
    public class DeleteContentFileFixture : CoreTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private const string ROOT_FOLDER = @"C:\Test\TV";
        private Game _game;
        private ContentFile _contentFile;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Path = Path.Combine(ROOT_FOLDER, "Game Title"))
                                     .Build();

            _contentFile = Builder<ContentFile>.CreateNew()
                                               .With(f => f.RelativePath = "Game Title - Content")
                                               .With(f => f.Path = Path.Combine(_game.Path, "Game Title - Content"))
                                               .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(_game.Path))
                  .Returns(ROOT_FOLDER);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(_contentFile.Path))
                  .Returns(_game.Path);

            Mocker.GetMock<IDiskElementService>()
                  .Setup(s => s.CanRemove(_contentFile, out It.Ref<string>.IsAny, null))
                  .Returns(true);
        }

        private void GivenRootFolderExists()
        {
            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolderPath(_game.Path))
                .Returns(ROOT_FOLDER);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(ROOT_FOLDER))
                  .Returns(true);
        }

        private void GivenRootFolderHasFolders()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(ROOT_FOLDER))
                  .Returns(new[] { _game.Path });
        }

        private void GivenGameFolderExists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_game.Path))
                  .Returns(true);
        }

        [Test]
        public void should_throw_if_root_folder_does_not_exist()
        {
            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_game, _contentFile));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_should_throw_if_root_folder_is_empty()
        {
            GivenRootFolderExists();

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_game, _contentFile));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_delete_from_db_if_game_folder_does_not_exist()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();

            Subject.DeleteContentFile(_game, _contentFile);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_contentFile, DeleteMediaFileReason.Manual), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Delete(_contentFile.Path, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_from_db_if_content_file_does_not_exist()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenGameFolderExists();

            Subject.DeleteContentFile(_game, _contentFile);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_contentFile, DeleteMediaFileReason.Manual), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Delete(_contentFile.Path, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_from_disk_and_db_if_content_file_exists()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenGameFolderExists();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_contentFile.Path))
                  .Returns(true);

            Subject.DeleteContentFile(_game, _contentFile);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Delete(_contentFile.Path, "Game Title"), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_contentFile, DeleteMediaFileReason.Manual), Times.Once());
        }

        [Test]
        public void should_handle_error_deleting_content_file()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenGameFolderExists();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_contentFile.Path))
                  .Returns(true);

            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.Delete(_contentFile.Path, "Game Title"))
                  .Throws(new IOException());

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_game, _contentFile));

            ExceptionVerification.ExpectedErrors(1);
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Delete(_contentFile.Path, "Game Title"), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_contentFile, DeleteMediaFileReason.Manual), Times.Never());
        }
    }
}
