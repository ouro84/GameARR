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
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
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

            _library = Path.Combine(TempFolder, "library", "pc");
            _game = new Game { Id = 1, Title = "Hades" };
            _download = Path.Combine(TempFolder, "downloads", "Hades-TENOKE");
            _destination = Path.Combine(_library, "Hades");

            Write(_download, "hades.exe", "new game");
            Write(_download, Path.Combine("data", "level.bin"), "level");
            Directory.CreateDirectory(_library);
            GivenPlatformFolders(_library);

            _localContent = new LocalContent
            {
                Game = _game,
                Path = _download,
                IsFolder = true,
                Contents = [new Content { Id = 3, PlatformId = 1, ReleaseDate = new DateTime(2020, 9, 17, 12, 0, 0, DateTimeKind.Utc) }]
            };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<Content>(), It.IsAny<Game>(), It.IsAny<ContentFile>(), "", null, It.IsAny<List<CustomFormat>>()))
                  .Returns(_destination);

            Mocker.GetMock<IImportScript>()
                  .Setup(s => s.TryImport(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LocalContent>(), It.IsAny<ContentFile>(), It.IsAny<TransferMode>()))
                  .Returns(ScriptImportDecision.DeferMove);

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByPlatform(1)).Returns([]);
            Mocker.SetConstant<ILibraryElementService>(Mocker.Resolve<LibraryElementService>());
            Mocker.SetConstant<IElementLayoutService>(Mocker.Resolve<ElementLayoutService>());
            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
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

        [Test]
        public void should_move_the_folder_of_a_game()
        {
            var contentFile = Mocker.Resolve<ContentFileMovingService>().MoveContentFile(_localContent.ToContentFile(), _localContent);

            contentFile.IsFolder.Should().BeTrue();
            contentFile.RelativePath.Should().Be("Hades");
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
            var contentFile = new ContentFile { PlatformId = 1, IsFolder = true, RelativePath = "Hades-TENOKE" };

            GivenPlatformFolders(Path.GetDirectoryName(_download));

            Mocker.Resolve<UpdateContentFileService>()
                  .ChangeFileDateForFile(contentFile, _localContent.Contents);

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
    }
}
