using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles
{
    // What remains on disk when a game is a folder, on real files
    [TestFixture]
    public class FolderGameFixture : CoreTest
    {
        private string _library;
        private Game _game;
        private string _download;
        private string _destination;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _library = Path.Combine(TempFolder, "library");
            _game = new Game { Id = 1, Title = "Hades", Path = Path.Combine(_library, "Hades") };
            _download = Path.Combine(TempFolder, "downloads", "Hades-TENOKE");
            _destination = Path.Combine(_game.Path, "PC", "Hades");

            Write(_download, "hades.exe", "new game");
            Write(_download, Path.Combine("data", "level.bin"), "level");
            Directory.CreateDirectory(_game.Path);

            _localContent = new LocalContent
            {
                Game = _game,
                Path = _download,
                IsFolder = true,
                Contents = [new Content { Id = 3, PlatformId = 5, ReleaseDate = new DateTime(2020, 9, 17, 12, 0, 0, DateTimeKind.Utc) }]
            };

            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(_library);
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.BuildPortPath(_game, 5)).Returns(Path.Combine(_game.Path, "PC"));
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<Content>(), It.IsAny<Game>(), It.IsAny<ContentFile>(), "", null, It.IsAny<List<CustomFormat>>()))
                  .Returns(_destination);

            Mocker.GetMock<IImportScript>()
                  .Setup(s => s.TryImport(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LocalContent>(), It.IsAny<ContentFile>(), It.IsAny<TransferMode>()))
                  .Returns(ScriptImportDecision.DeferMove);

            Mocker.SetConstant<IGameFolderTransferService>(Mocker.Resolve<GameFolderTransferService>());
        }

        private static void Write(string folder, string file, string text)
        {
            var path = Path.Combine(folder, file);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        private static void VerifyNewGame(string folder)
        {
            File.ReadAllText(Path.Combine(folder, "hades.exe")).Should().Be("new game");
            File.ReadAllText(Path.Combine(folder, "data", "level.bin")).Should().Be("level");
        }

        private ContentFile GivenExistingGame(bool isFolder)
        {
            var relativePath = Path.Combine("PC", isFolder ? "Hades old" : "Hades old.iso");

            Write(_game.Path, isFolder ? Path.Combine(relativePath, "old.exe") : relativePath, "old game");

            var contentFile = new ContentFile { Id = 9, IsFolder = isFolder, RelativePath = relativePath, Path = Path.Combine(_game.Path, relativePath) };

            _localContent.Contents.Single().ContentFileId = 9;
            _localContent.Contents.Single().ContentFile = contentFile;

            return contentFile;
        }

        private string ReadExistingGame(ContentFile contentFile)
        {
            return File.ReadAllText(contentFile.IsFolder ? Path.Combine(contentFile.Path, "old.exe") : contentFile.Path);
        }

        [Test]
        public void should_move_the_folder_of_a_game()
        {
            var contentFile = Mocker.Resolve<ContentFileMovingService>().MoveContentFile(_localContent.ToContentFile(), _localContent);

            contentFile.IsFolder.Should().BeTrue();
            contentFile.RelativePath.Should().Be(Path.Combine("PC", "Hades"));
            VerifyNewGame(_destination);
            Directory.Exists(_download).Should().BeFalse();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_leave_the_download_of_a_copied_game(bool copyUsingHardlinks)
        {
            Mocker.GetMock<IConfigService>().Setup(s => s.CopyUsingHardlinks).Returns(copyUsingHardlinks);

            Mocker.Resolve<ContentFileMovingService>().CopyContentFile(_localContent.ToContentFile(), _localContent);

            VerifyNewGame(_destination);
            VerifyNewGame(_download);
        }

        [Test]
        public void should_not_touch_a_folder_with_the_same_name()
        {
            Write(_destination, "hades.exe", "another game");

            Assert.Throws<DestinationAlreadyExistsException>(() =>
                Mocker.Resolve<ContentFileMovingService>().MoveContentFile(_localContent.ToContentFile(), _localContent));

            File.ReadAllText(Path.Combine(_destination, "hades.exe")).Should().Be("another game");
            Directory.GetFileSystemEntries(_destination).Should().ContainSingle();
            VerifyNewGame(_download);
        }

        [Test]
        public void should_set_the_date_of_the_folder_and_leave_its_files()
        {
            Mocker.GetMock<IConfigService>().Setup(s => s.FileDate).Returns(FileDateType.LocalReleaseDate);

            var file = Path.Combine(_download, "hades.exe");
            var lastWrite = File.GetLastWriteTimeUtc(file);
            var contentFile = new ContentFile { IsFolder = true, RelativePath = "Hades-TENOKE" };

            Mocker.Resolve<UpdateContentFileService>()
                  .ChangeFileDateForFile(contentFile, new Game { Path = Path.GetDirectoryName(_download) }, _localContent.Contents);

            Directory.GetLastWriteTimeUtc(_download).Should().Be(_localContent.Contents.Single().ReleaseDate);
            File.GetLastWriteTimeUtc(file).Should().Be(lastWrite);
        }

        [Test]
        public void should_set_the_permissions_of_the_folder()
        {
            Mocker.GetMock<IConfigService>().Setup(s => s.SetPermissionsLinux).Returns(OsInfo.IsLinux);
            Mocker.GetMock<IConfigService>().Setup(s => s.ChmodFolder).Returns("755");
            Mocker.GetMock<IConfigService>().Setup(s => s.ChownGroup).Returns("");

            // A failure is logged as a warning, which fails the test
            Mocker.Resolve<MediaFileAttributeService>().SetGameFolderPermissions(_download);

            VerifyNewGame(_download);
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void should_not_delete_anything_when_a_folder_is_replaced(bool existingIsFolder, bool newIsFolder)
        {
            var existingGame = GivenExistingGame(existingIsFolder);

            if (!newIsFolder)
            {
                _localContent.IsFolder = false;
                _localContent.Path = Path.Combine(_download, "hades.exe");
            }

            Assert.Throws<NotSupportedException>(() =>
                Mocker.Resolve<UpgradeMediaFileService>().UpgradeContentFile(_localContent.ToContentFile(), _localContent));

            ReadExistingGame(existingGame).Should().Be("old game");
            VerifyNewGame(_download);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<ContentFile>(), It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }

        [Test]
        public void should_not_delete_the_folder_of_a_game_nor_its_record()
        {
            var existingGame = GivenExistingGame(true);

            Assert.Throws<NzbDroneClientException>(() =>
                Mocker.Resolve<Core.MediaFiles.MediaFileDeletionService>().DeleteContentFile(_game, existingGame));

            ReadExistingGame(existingGame).Should().Be("old game");

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<ContentFile>(), It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }

        [Test]
        public void should_only_remove_the_empty_folders_outside_of_the_other_games_after_a_deletion()
        {
            Mocker.GetMock<IConfigService>().Setup(s => s.DeleteEmptyFolders).Returns(true);

            var existingGame = GivenExistingGame(true);
            var saves = Path.Combine(existingGame.Path, "saves");
            var emptyPort = Path.Combine(_game.Path, "PS2");

            Directory.CreateDirectory(saves);
            Directory.CreateDirectory(emptyPort);

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFolderPaths(_game)).Returns([existingGame.Path]);

            var deletedFile = new ContentFile { Path = Path.Combine(emptyPort, "Hades.iso"), Game = _game };

            Mocker.Resolve<Core.MediaFiles.MediaFileDeletionService>().Handle(new ContentFileDeletedEvent(deletedFile, DeleteMediaFileReason.Manual));

            Directory.Exists(emptyPort).Should().BeFalse();
            Directory.Exists(saves).Should().BeTrue();
            ReadExistingGame(existingGame).Should().Be("old game");
        }
    }
}
