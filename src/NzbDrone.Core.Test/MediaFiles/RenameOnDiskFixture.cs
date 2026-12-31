using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    // What remains on disk after a rename, on real files
    [TestFixture]
    public class RenameOnDiskFixture : CoreTest<RenameContentFileService>
    {
        private Game _game;
        private string _portFolder;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _game = new Game { Id = 1, Title = "Hades", Path = Path.Combine(TempFolder, "Hades") };
            _portFolder = Path.Combine(_game.Path, "PC");

            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(1)).Returns(_game);
            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(TempFolder);
            Mocker.GetMock<IContentService>().Setup(s => s.GetContentsByFileId(9)).Returns([new Content { Id = 3, PlatformId = 5 }]);
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.BuildPortPath(_game, 5)).Returns(_portFolder);

            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
            Mocker.SetConstant<IMoveContentFiles>(Mocker.Resolve<ContentFileMovingService>());
        }

        private void GivenGame(string name, bool isFolder, string text)
        {
            var path = Path.Combine(_portFolder, name);

            Directory.CreateDirectory(isFolder ? Path.Combine(path, "saves") : _portFolder);
            File.WriteAllText(isFolder ? Path.Combine(path, "hades.exe") : path, text);
        }

        private string Read(string name, bool isFolder)
        {
            return File.ReadAllText(isFolder ? Path.Combine(_portFolder, name, "hades.exe") : Path.Combine(_portFolder, name));
        }

        private string[] GetNames()
        {
            return Directory.GetFileSystemEntries(_portFolder).Select(Path.GetFileName).ToArray();
        }

        private ContentFile Rename(string name, string newName, bool isFolder)
        {
            var file = new ContentFile { Id = 9, GameId = 1, IsFolder = isFolder, RelativePath = Path.Combine("PC", name) };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.Get(It.IsAny<IEnumerable<int>>())).Returns([file]);
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<Content>(), _game, file, It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(Path.Combine(_portFolder, newName));

            Subject.Execute(new RenameFilesCommand(1, [9]));

            return file;
        }

        [TestCase("Hades-TENOKE", "Hades (2020)", true)]
        [TestCase("hades", "Hades", true)]
        [TestCase("hades-rune.iso", "Hades (2020).iso", false)]
        [TestCase("hades.iso", "Hades.iso", false)]
        public void should_rename_a_game(string name, string newName, bool isFolder)
        {
            GivenGame(name, isFolder, "game");

            var file = Rename(name, newName, isFolder);

            GetNames().Should().Equal(newName);
            Read(newName, isFolder).Should().Be("game");
            file.RelativePath.Should().Be(Path.Combine("PC", newName));
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(file), Times.Once());

            if (isFolder)
            {
                Directory.Exists(Path.Combine(_portFolder, newName, "saves")).Should().BeTrue();
            }
        }

        [TestCase("Hades-TENOKE", "Hades", true)]
        [TestCase("hades-rune.iso", "Hades.iso", false)]
        public void should_leave_the_empty_folders_around_a_renamed_game(string name, string newName, bool isFolder)
        {
            var emptyFolders = new[] { Path.Combine(_portFolder, "Unknown", "saves"), Path.Combine(_game.Path, "PS2") };

            GivenGame(name, isFolder, "game");
            emptyFolders.ToList().ForEach(folder => Directory.CreateDirectory(folder));

            Rename(name, newName, isFolder);

            Read(newName, isFolder).Should().Be("game");
            emptyFolders.Should().OnlyContain(folder => Directory.Exists(folder));
        }

        [TestCase("Hades-TENOKE", "Hades", true)]
        [TestCase("hades-rune.iso", "Hades.iso", false)]
        public void should_not_rename_over_another_game(string name, string newName, bool isFolder)
        {
            GivenGame(name, isFolder, "game");
            GivenGame(newName, isFolder, "another game");

            Rename(name, newName, isFolder);

            GetNames().Should().BeEquivalentTo(name, newName);
            Read(name, isFolder).Should().Be("game");
            Read(newName, isFolder).Should().Be("another game");
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.IsAny<ContentFile>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_take_another_case_for_the_same_game_on_linux()
        {
            if (!OsInfo.IsLinux)
            {
                PosixOnly();
                return;
            }

            GivenGame("hades", true, "game");
            GivenGame("Hades", true, "another game");

            Rename("hades", "Hades", true);

            Read("hades", true).Should().Be("game");
            Read("Hades", true).Should().Be("another game");
            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_leave_a_game_that_is_running()
        {
            WindowsOnly();
            GivenGame("Hades-TENOKE", true, "game");

            using (File.Open(Path.Combine(_portFolder, "Hades-TENOKE", "hades.exe"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Rename("Hades-TENOKE", "Hades", true);
            }

            Read("Hades-TENOKE", true).Should().Be("game");
            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }
    }
}
