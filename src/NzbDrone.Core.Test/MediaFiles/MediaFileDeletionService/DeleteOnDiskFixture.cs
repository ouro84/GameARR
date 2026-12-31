using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    // What remains on disk after a deletion, on real files
    [TestFixture]
    public class DeleteOnDiskFixture : CoreTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private string _bin;
        private string _library;
        private Game _game;
        private ContentFile _folderFile;
        private ContentFile _file;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _bin = Path.Combine(TempFolder, "bin");
            _library = Path.Combine(TempFolder, "library");
            _game = new Game { Id = 1, Title = "Hades", Path = Path.Combine(_library, "Hades") };
            _folderFile = new ContentFile { Id = 1, GameId = 1, IsFolder = true, RelativePath = Path.Combine("PC", "Hades") };
            _file = new ContentFile { Id = 2, GameId = 1, RelativePath = Path.Combine("PS2", "Hades.iso") };

            Write(Path.Combine(_game.Path, "PC", "Hades", "hades.exe"));
            Write(Path.Combine(_game.Path, "PC", "Hades", "data", "level.bin"));
            Write(Path.Combine(_game.Path, "PS2", "Hades.iso"));
            Write(Path.Combine(_library, "Another", "game.iso"));

            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(_library);
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = _library }]);
            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(1)).Returns(_game);
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(() => new Dictionary<int, string> { { 1, _game.Path }, { 2, Path.Combine(_library, "Another") } });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGame(1)).Returns([_folderFile, _file]);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGameIds(It.IsAny<List<int>>())).Returns([_folderFile, _file]);

            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
            Mocker.SetConstant<IRecycleBinProvider>(Mocker.Resolve<RecycleBinProvider>());
            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());
        }

        private void GivenRecycleBin(bool isConfigured = true)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(isConfigured ? _bin : "");
        }

        private static void Write(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Path.GetFileName(path));
        }

        private string[] GetFiles(string folder)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/')).ToArray()
                : [];
        }

        private void VerifyDeletedFromDatabase(ContentFile contentFile, Times times)
        {
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(contentFile, DeleteMediaFileReason.Manual), times);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_delete_the_whole_folder_of_a_game_and_nothing_else(bool hasBin)
        {
            GivenRecycleBin(hasBin);

            Subject.DeleteContentFile(_game, _folderFile);

            GetFiles(_library).Should().BeEquivalentTo("Hades/PS2/Hades.iso", "Another/game.iso");
            Directory.GetFileSystemEntries(Path.Combine(_game.Path, "PC")).Should().BeEmpty();
            GetFiles(_bin).Should().BeEquivalentTo(hasBin ? ["Hades/PC/Hades/hades.exe", "Hades/PC/Hades/data/level.bin"] : []);
            VerifyDeletedFromDatabase(_folderFile, Times.Once());
        }

        // An import by hard link shares its files with the torrent
        [TestCase(true)]
        [TestCase(false)]
        public void should_leave_a_seeding_torrent_as_it_is(bool hasBin)
        {
            GivenRecycleBin(hasBin);

            var torrent = Path.Combine(TempFolder, "downloads");
            var date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var links = new Dictionary<string, string>
            {
                { Path.Combine(torrent, "Hades", "hades.exe"), Path.Combine(_game.Path, "PC", "Hades", "hades.exe") },
                { Path.Combine(torrent, "Hades", "data", "level.bin"), Path.Combine(_game.Path, "PC", "Hades", "data", "level.bin") },
                { Path.Combine(torrent, "Hades.iso"), Path.Combine(_game.Path, "PS2", "Hades.iso") }
            };

            foreach (var (source, link) in links)
            {
                Write(source);
                File.SetLastWriteTimeUtc(source, date);
                File.Delete(link);
                Mocker.Resolve<IDiskProvider>().TryCreateHardLink(source, link).Should().BeTrue();
            }

            Subject.DeleteContentFile(_game, _folderFile);
            Subject.DeleteContentFile(_game, _file);

            GetFiles(_game.Path).Should().BeEmpty();
            links.Keys.Should().OnlyContain(path => File.ReadAllText(path) == Path.GetFileName(path));
            links.Keys.Select(File.GetLastWriteTimeUtc).Should().OnlyContain(d => d == date);
        }

        [Test]
        public void should_delete_every_game_with_the_command()
        {
            GivenRecycleBin();

            Subject.Execute(new DeleteGameFilesCommand { GameIds = [1] });

            GetFiles(_library).Should().BeEquivalentTo("Another/game.iso");
            GetFiles(_bin).Should().BeEquivalentTo("Hades/PC/Hades/hades.exe", "Hades/PC/Hades/data/level.bin", "Hades/PS2/Hades.iso");
            VerifyDeletedFromDatabase(_folderFile, Times.Once());
            VerifyDeletedFromDatabase(_file, Times.Once());
        }

        [TestCase("")]
        [TestCase(".")]
        [TestCase("..")]
        [TestCase("PC/../..")]
        [TestCase("../Another")]
        public void should_never_delete_the_game_folder_nor_what_is_outside_of_it(string relativePath)
        {
            var files = GetFiles(_library);

            _folderFile.RelativePath = relativePath;

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_game, _folderFile));

            GetFiles(_library).Should().BeEquivalentTo(files);
            VerifyDeletedFromDatabase(_folderFile, Times.Never());
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_delete_a_folder_that_took_the_place_of_a_linked_file()
        {
            var files = GetFiles(_library);

            _folderFile.IsFolder = false;
            Subject.DeleteContentFile(_game, _folderFile);

            GetFiles(_library).Should().BeEquivalentTo(files);
            VerifyDeletedFromDatabase(_folderFile, Times.Once());
        }

        [Test]
        public void should_keep_the_record_of_a_game_that_is_running()
        {
            WindowsOnly();

            var files = GetFiles(_library);

            using (File.Open(Path.Combine(_game.Path, "PC", "Hades", "data", "level.bin"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_game, _folderFile));
            }

            GetFiles(_library).Should().BeEquivalentTo(files);
            VerifyDeletedFromDatabase(_folderFile, Times.Never());
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_refuse_a_file_of_another_game()
        {
            var files = GetFiles(_library);

            _file.GameId = 2;

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_game, _file));

            GetFiles(_library).Should().BeEquivalentTo(files);
            VerifyDeletedFromDatabase(_file, Times.Never());
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_leave_the_empty_folders_around_a_deleted_file()
        {
            Directory.CreateDirectory(Path.Combine(_game.Path, "PS2", "empty"));

            Subject.DeleteContentFile(_game, _folderFile);
            Subject.DeleteContentFile(_game, _file);

            GetFiles(_library).Should().Equal("Another/game.iso");
            Directory.Exists(Path.Combine(_game.Path, "PC")).Should().BeTrue();
            Directory.Exists(Path.Combine(_game.Path, "PS2", "empty")).Should().BeTrue();
        }
    }
}
