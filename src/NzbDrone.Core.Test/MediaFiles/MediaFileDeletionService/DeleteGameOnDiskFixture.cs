using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    // What remains on disk after the deletion of a Game, on real files. Two Games may share a folder.
    [TestFixture]
    public class DeleteGameOnDiskFixture : CoreTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private string _bin;
        private string _library;
        private Dictionary<int, string> _gamePaths;
        private List<ContentFile> _files;
        private Game _hades;
        private Game _another;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _bin = Path.Combine(TempFolder, "bin");
            _library = Path.Combine(TempFolder, "library");
            _gamePaths = [];
            _files = [];
            _hades = GivenGame(1, "Hades");
            _another = GivenGame(2, "Another");

            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = _library }]);
            Mocker.GetMock<IGameService>().Setup(s => s.GetAllGamePaths()).Returns(() => new Dictionary<int, string>(_gamePaths));
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByGameIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _files.Where(f => ids.Contains(f.GameId)).ToList());

            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
            Mocker.SetConstant<IRecycleBinProvider>(Mocker.Resolve<RecycleBinProvider>());
            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());
        }

        private Game GivenGame(int id, string folder)
        {
            var game = new Game { Id = id, Title = $"Game {id}", Path = GetPath(folder) };

            _gamePaths[id] = game.Path;
            Directory.CreateDirectory(game.Path);

            return game;
        }

        private void GivenRecycleBin(bool isConfigured)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(isConfigured ? _bin : "");
        }

        private string GetPath(string path)
        {
            return Path.Combine(_library, Path.Combine(path.Split('/')));
        }

        private void GivenFiles(params string[] paths)
        {
            foreach (var path in paths.Select(GetPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, Path.GetFileName(path));
            }
        }

        private ContentFile GivenLinked(Game game, string relativePath, bool isFolder = false)
        {
            var file = new ContentFile
            {
                Id = _files.Count + 1,
                GameId = game.Id,
                Game = game,
                IsFolder = isFolder,
                RelativePath = relativePath.Replace('/', Path.DirectorySeparatorChar)
            };

            _files.Add(file);

            return file;
        }

        // The subscribers of the event run at the same time: the rows of the files may be deleted before or after
        private void DeleteGames(bool areRowsDeleted, params Game[] games)
        {
            var ids = games.Select(g => g.Id).ToList();
            var files = _files.Where(f => ids.Contains(f.GameId)).ToList();

            ids.ForEach(id => _gamePaths.Remove(id));

            if (areRowsDeleted)
            {
                _files.RemoveAll(files.Contains);
            }

            Subject.HandleAsync(new GameDeletedEvent(games.ToList(), files, true, false));
        }

        private void DeleteGames(params Game[] games)
        {
            DeleteGames(true, games);
        }

        private static string[] GetFiles(string folder)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/')).ToArray()
                : [];
        }

        // Windows asks for a privilege to create a symbolic link, not a junction
        private static void CreateFolderLink(string link, string target)
        {
            if (OsInfo.IsNotWindows)
            {
                Directory.CreateSymbolicLink(link, target);
                return;
            }

            using var process = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { CreateNoWindow = true });

            process.WaitForExit();
            process.ExitCode.Should().Be(0);
        }

        [Test]
        public void should_leave_everything_that_is_not_linked_to_the_game([Values] bool hasBin, [Values] bool areRowsDeleted)
        {
            GivenRecycleBin(hasBin);
            _another.Path = _gamePaths[2] = _hades.Path;

            GivenFiles("Hades/PC/Hades/hades.exe",
                "Hades/PC/Hades/data/level.bin",
                "Hades/PS2/Hades.iso",
                "Hades/PS2/Another.iso",
                "Hades/unknown.iso",
                "Hades/PC/Unknown/unknown.exe");
            Directory.CreateDirectory(GetPath("Hades/PC/Unknown/saves"));
            Directory.CreateDirectory(GetPath("Hades/empty"));
            GivenLinked(_hades, "PC/Hades", true);
            GivenLinked(_hades, "PS2/Hades.iso");
            GivenLinked(_another, "PS2/Another.iso");

            DeleteGames(areRowsDeleted, _hades);

            GetFiles(_library).Should().BeEquivalentTo("Hades/PS2/Another.iso", "Hades/unknown.iso", "Hades/PC/Unknown/unknown.exe");
            Directory.Exists(GetPath("Hades/PC/Unknown/saves")).Should().BeTrue();
            Directory.Exists(GetPath("Hades/empty")).Should().BeTrue();
            GetFiles(_bin).Should().BeEquivalentTo(hasBin ? ["Hades/PC/Hades/hades.exe", "Hades/PC/Hades/data/level.bin", "Hades/PS2/Hades.iso"] : []);
        }

        [Test]
        public void should_leave_the_empty_folder_of_the_game([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("Hades/Hades.iso");
            GivenLinked(_hades, "Hades.iso");

            DeleteGames(_hades);

            Directory.Exists(_hades.Path).Should().BeTrue();
            Directory.GetFileSystemEntries(_hades.Path).Should().BeEmpty();
        }

        [Test]
        public void should_delete_nothing_for_a_game_without_files([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("Hades/Hades.iso");

            DeleteGames(_hades);

            GetFiles(_library).Should().Equal("Hades/Hades.iso");
            Directory.Exists(_bin).Should().BeFalse();
        }

        [Test]
        public void should_delete_nothing_when_the_files_are_kept()
        {
            GivenFiles("Hades/Hades.iso");
            var file = GivenLinked(_hades, "Hades.iso");

            Subject.HandleAsync(new GameDeletedEvent([_hades], [file], false, false));

            GetFiles(_library).Should().Equal("Hades/Hades.iso");
        }

        // An empty path or a dot is the folder of the game, the others are outside of it
        [Test]
        public void should_refuse_a_path_outside_of_the_game_folder_and_go_on([Values("", ".", "..", "../Another", "../Another/Another.iso", "PC/../../Another", "...")] string relativePath,
            [Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("Hades/unknown.iso", "Hades/Hades.iso", "Another/Another.iso");
            GivenLinked(_hades, relativePath, !relativePath.EndsWith(".iso"));
            GivenLinked(_hades, "Hades.iso");

            DeleteGames(_hades);

            GetFiles(_library).Should().BeEquivalentTo("Hades/unknown.iso", "Another/Another.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_an_absolute_path()
        {
            GivenFiles("Another/Another.iso");
            GivenLinked(_hades, "x").RelativePath = GetPath("Another/Another.iso");

            DeleteGames(_hades);

            GetFiles(_library).Should().Equal("Another/Another.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_go_on_with_the_next_game_after_a_refusal([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("Hades/PC/hades.exe", "Hades/PC/Third/third.iso", "Another/Another.iso");
            GivenLinked(_hades, "PC", true);
            GivenLinked(_another, "Another.iso");
            GivenGame(3, "Hades/PC/Third");

            DeleteGames(_hades, _another);

            GetFiles(_library).Should().BeEquivalentTo("Hades/PC/hades.exe", "Hades/PC/Third/third.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_go_on_with_the_next_element_after_a_failure([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("Hades/One.iso", "Hades/Two.iso", "Another/Another.iso");
            GivenLinked(_hades, "One.iso");
            GivenLinked(_hades, "Two.iso");
            GivenLinked(_another, "Another.iso");

            var recycleBin = Mocker.Resolve<IRecycleBinProvider>();
            var failingBin = new Mock<IRecycleBinProvider>();

            failingBin.Setup(s => s.Delete(It.IsAny<string>(), It.IsAny<string>()))
                      .Returns<string, string>((path, subfolder) => path == GetPath("Hades/One.iso")
                          ? throw new IOException("The disk is full")
                          : recycleBin.Delete(path, subfolder));
            Mocker.SetConstant(failingBin.Object);

            DeleteGames(_hades, _another);

            GetFiles(_library).Should().Equal("Hades/One.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_leave_a_game_that_is_running_whole_and_go_on([Values] bool hasBin)
        {
            WindowsOnly();
            GivenRecycleBin(hasBin);
            GivenFiles("Hades/PC/Hades/hades.exe", "Hades/PC/Hades/data/level.bin", "Hades/PS2/Hades.iso", "Another/Another.iso");
            GivenLinked(_hades, "PC/Hades", true);
            GivenLinked(_hades, "PS2/Hades.iso");
            GivenLinked(_another, "Another.iso");

            using (File.Open(GetPath("Hades/PC/Hades/data/level.bin"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                DeleteGames(_hades, _another);
            }

            GetFiles(_library).Should().BeEquivalentTo("Hades/PC/Hades/hades.exe", "Hades/PC/Hades/data/level.bin");
            Directory.GetFileSystemEntries(GetPath("Hades/PC")).Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_go_on_after_an_element_that_is_no_longer_on_disk()
        {
            GivenFiles("Hades/Hades.iso", "Hades/Folder.iso/file.bin");
            GivenLinked(_hades, "Missing.iso");
            GivenLinked(_hades, "Missing", true);
            GivenLinked(_hades, "Folder.iso");
            GivenLinked(_hades, "Hades.iso");

            DeleteGames(_hades);

            GetFiles(_library).Should().Equal("Hades/Folder.iso/file.bin");
        }

        [Test]
        public void should_do_nothing_when_the_folder_of_the_game_is_missing()
        {
            Directory.Delete(_hades.Path);
            GivenLinked(_hades, "Hades.iso");

            DeleteGames(_hades);

            Directory.GetFileSystemEntries(_library).Should().Equal(_another.Path);
        }

        [TestCase("PC/Hades", true, "PC/Hades/dlc/another.iso", false)]
        [TestCase("PC/Hades/dlc/another.iso", false, "PC/Hades", true)]
        [TestCase("PC/Hades", true, "PC/Hades", true)]
        public void should_never_delete_what_belongs_to_another_file_too(string path, bool isFolder, string otherPath, bool otherIsFolder)
        {
            _another.Path = _gamePaths[2] = _hades.Path;
            GivenFiles("Hades/PC/Hades/hades.exe", "Hades/PC/Hades/dlc/another.iso", "Hades/PC/Hades.iso");
            GivenLinked(_hades, path, isFolder);
            GivenLinked(_hades, "PC/Hades.iso");
            GivenLinked(_another, otherPath, otherIsFolder);

            DeleteGames(_hades);

            GetFiles(_library).Should().BeEquivalentTo("Hades/PC/Hades/hades.exe", "Hades/PC/Hades/dlc/another.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        // The answer must not change with the subscriber that comes first
        [Test]
        public void should_give_the_same_answer_whether_the_rows_are_deleted_or_not([Values] bool areRowsDeleted)
        {
            GivenFiles("Hades/PC/Hades/hades.exe", "Hades/PC/Hades/dlc/dlc.iso");
            GivenLinked(_hades, "PC/Hades", true);
            GivenLinked(_hades, "PC/Hades/dlc/dlc.iso");

            DeleteGames(areRowsDeleted, _hades);

            GetFiles(_library).Should().HaveCount(2);
            ExceptionVerification.ExpectedWarns(2);
        }

        // Its folder may hold what no Content is linked to
        [Test]
        public void should_never_delete_the_folder_of_another_game_deleted_at_the_same_time()
        {
            var third = GivenGame(3, "Hades/PC/Third");

            GivenFiles("Hades/PC/hades.exe", "Hades/PC/Third/unknown.iso");
            GivenLinked(_hades, "PC", true);

            DeleteGames(_hades, third);

            GetFiles(_library).Should().BeEquivalentTo("Hades/PC/hades.exe", "Hades/PC/Third/unknown.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_never_delete_the_recycling_bin()
        {
            GivenFiles("Hades/PC/hades.exe", "Hades/PC/bin/old.iso");
            GivenLinked(_hades, "PC", true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath("Hades/PC/bin"));

            DeleteGames(_hades);

            GetFiles(_library).Should().BeEquivalentTo("Hades/PC/hades.exe", "Hades/PC/bin/old.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_only_delete_the_link_to_a_folder([Values] bool hasBin, [Values] bool isInsideTheElement)
        {
            GivenRecycleBin(hasBin);

            var target = Path.Combine(TempFolder, "elsewhere");

            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, "hades.exe"), "hades.exe");
            GivenFiles("Hades/PC/other.txt");
            CreateFolderLink(GetPath("Hades/PC/link"), target);
            GivenLinked(_hades, isInsideTheElement ? "PC" : "PC/link", true);

            DeleteGames(_hades);

            Directory.Exists(GetPath("Hades/PC/link")).Should().BeFalse();
            GetFiles(target).Should().Equal("hades.exe");
            File.Exists(GetPath("Hades/PC/other.txt")).Should().Be(!isInsideTheElement);
        }

        [Test]
        public void should_only_delete_the_link_to_a_file([Values] bool hasBin)
        {
            PosixOnly();
            GivenRecycleBin(hasBin);

            var target = Path.Combine(TempFolder, "elsewhere.iso");

            File.WriteAllText(target, "game");
            File.CreateSymbolicLink(GetPath("Hades/Hades.iso"), target);
            GivenLinked(_hades, "Hades.iso");

            DeleteGames(_hades);

            File.Exists(GetPath("Hades/Hades.iso")).Should().BeFalse();
            File.ReadAllText(target).Should().Be("game");
        }

        [Test]
        public void should_only_delete_its_elements_when_the_folder_of_the_game_is_the_root_folder()
        {
            _hades.Path = _gamePaths[1] = _library;
            GivenFiles("Hades.iso", "unknown.iso", "Another/Another.iso");
            GivenLinked(_hades, "Hades.iso");
            GivenLinked(_another, "Another.iso");

            DeleteGames(_hades);

            GetFiles(_library).Should().BeEquivalentTo("unknown.iso", "Another/Another.iso");
        }

        [Test]
        public void should_log_the_path_and_the_reason_of_a_refusal()
        {
            var target = new MemoryTarget { Layout = "${level} ${message}" };

            using var factory = new LogFactory();

            factory.Configuration = new LoggingConfiguration(factory);
            factory.Configuration.AddRuleForAllLevels(target);
            factory.ReconfigExistingLoggers();

            Mocker.SetConstant(factory.GetLogger("Deletion"));
            GivenFiles("Hades/PC/hades.exe", "Hades/PC/bin/old.iso");
            GivenLinked(_hades, "PC", true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath("Hades/PC/bin"));

            DeleteGames(_hades);

            target.Logs.Should().ContainSingle(log => log.StartsWith("Warn") && log.Contains(GetPath("Hades/PC")) && log.Contains("recycling bin"));
        }
    }
}
