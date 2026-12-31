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
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    // What remains on disk after the deletion of a Game, in folders that two Games share
    [TestFixture]
    public class DeleteGameOnDiskFixture : LibraryTest<Core.MediaFiles.MediaFileDeletionService>
    {
        // The subscribers of the event run at the same time: the rows of the files may be deleted before or after
        private void DeleteGames(bool areRowsDeleted, params Game[] games)
        {
            var files = Files.Where(f => games.Any(g => g.Id == f.GameId)).ToList();

            files.ForEach(f => f.Game = games.Single(g => g.Id == f.GameId));

            var message = new GameDeletedEvent(games.ToList(), files, true, false);

            Mocker.Resolve<IGameRepository>().DeleteMany(games.Select(g => g.Id));

            if (areRowsDeleted)
            {
                Mocker.Resolve<MediaFileService>().HandleAsync(message);
            }

            Subject.HandleAsync(message);
        }

        private void DeleteGames(params Game[] games)
        {
            DeleteGames(true, games);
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
            GivenFiles("pc/Hades (2020)/hades.exe",
                "pc/Hades (2020)/data/level.bin",
                "pc/Unknown/unknown.exe",
                "ps2/Hades (2020).iso",
                "ps2/Celeste (2018).iso",
                "ps2/unknown.iso");
            Directory.CreateDirectory(GetPath("pc/Unknown/saves"));
            Directory.CreateDirectory(GetPath("pc/empty"));
            GivenLinked(Hades, "pc/Hades (2020)", true);
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            DeleteGames(areRowsDeleted, Hades);

            LibraryFiles.Should().BeEquivalentTo("ps2/Celeste (2018).iso", "ps2/unknown.iso", "pc/Unknown/unknown.exe");
            VerifyFolderExists("pc/Unknown/saves");
            VerifyFolderExists("pc/empty");
            BinFiles.Should().BeEquivalentTo(hasBin ? ["Hades (2020)/hades.exe", "Hades (2020)/data/level.bin", "Hades (2020).iso"] : []);
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
        }

        [Test]
        public void should_leave_the_empty_folder_of_the_platform([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("ps2/Hades (2020).iso");
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            DeleteGames(Hades);

            VerifyFolderExists("ps2");
            Directory.GetFileSystemEntries(GetPath("ps2")).Should().BeEmpty();
        }

        // Its name is the one that GameARR would give to the game
        [Test]
        public void should_delete_nothing_for_a_game_without_files([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("ps2/Hades (2020).iso");

            DeleteGames(Hades);

            LibraryFiles.Should().Equal("ps2/Hades (2020).iso");
            Directory.Exists(Bin).Should().BeFalse();
        }

        [Test]
        public void should_delete_nothing_when_the_files_are_kept()
        {
            GivenFiles("ps2/Hades (2020).iso");

            var file = GivenLinked(Hades, "ps2/Hades (2020).iso");

            Subject.HandleAsync(new GameDeletedEvent([Hades], [file], false, false));

            LibraryFiles.Should().Equal("ps2/Hades (2020).iso");
        }

        // An empty name or a dot is the folder of the Platform, the others are not directly in it
        [Test]
        public void should_refuse_what_is_not_directly_in_the_folder_of_the_platform_and_go_on(
            [Values("", ".", "..", "../ps2", "../ps2/Celeste (2018).iso", "Hades (2020)/../../ps2", "Unknown/unknown.exe", "...")] string relativePath,
            [Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("pc/Unknown/unknown.exe", "ps2/Hades (2020).iso", "ps2/Celeste (2018).iso");
            GivenLinked(Hades, "pc/" + relativePath, !relativePath.EndsWith(".iso") && !relativePath.EndsWith(".exe"));
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            DeleteGames(Hades);

            LibraryFiles.Should().BeEquivalentTo("pc/Unknown/unknown.exe", "ps2/Celeste (2018).iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_an_absolute_path()
        {
            GivenFiles("pc/unknown.exe", "ps2/Celeste (2018).iso");

            var file = GivenLinked(Hades, "pc/x");

            file.RelativePath = GetPath("ps2/Celeste (2018).iso");
            Mocker.Resolve<IMediaFileRepository>().Update(file);

            DeleteGames(Hades);

            LibraryFiles.Should().BeEquivalentTo("pc/unknown.exe", "ps2/Celeste (2018).iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_go_on_with_the_next_game_after_a_refusal([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/snes/unknown.sfc", "ps2/Celeste (2018).iso");
            GivenPlatformFolder("snes", GetPath("pc/Hades (2020)/snes"));
            GivenLinked(Hades, "pc/Hades (2020)", true);
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            DeleteGames(Hades, Celeste);

            LibraryFiles.Should().BeEquivalentTo("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/snes/unknown.sfc");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_go_on_with_the_next_element_after_a_failure([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            GivenFiles("pc/Hades (2020).exe", "ps2/Hades (2020).iso", "ps2/Celeste (2018).iso");
            GivenLinked(Hades, "pc/Hades (2020).exe");
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            var recycleBin = Mocker.Resolve<IRecycleBinProvider>();
            var failingBin = new Mock<IRecycleBinProvider>();

            failingBin.Setup(s => s.Delete(It.IsAny<string>()))
                      .Returns<string>(path => path == GetPath("pc/Hades (2020).exe")
                          ? throw new IOException("The disk is full")
                          : recycleBin.Delete(path));
            Mocker.SetConstant(failingBin.Object);

            DeleteGames(Hades, Celeste);

            LibraryFiles.Should().Equal("pc/Hades (2020).exe");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_leave_a_game_that_is_running_whole_and_go_on([Values] bool hasBin)
        {
            WindowsOnly();
            GivenRecycleBin(hasBin);
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/data/level.bin", "ps2/Hades (2020).iso", "ps2/Celeste (2018).iso");
            GivenLinked(Hades, "pc/Hades (2020)", true);
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            using (File.Open(GetPath("pc/Hades (2020)/data/level.bin"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                DeleteGames(Hades, Celeste);
            }

            LibraryFiles.Should().BeEquivalentTo("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/data/level.bin");
            Directory.GetFileSystemEntries(GetPath("pc")).Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_go_on_after_an_element_that_is_no_longer_on_disk()
        {
            GivenFiles("pc/unknown.exe", "ps2/Folder.iso/file.bin", "ps2/Hades (2020).iso");
            GivenLinked(Hades, "pc/Missing.exe");
            GivenLinked(Hades, "pc/Missing", true);
            GivenLinked(Hades, "ps2/Folder.iso");
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            DeleteGames(Hades);

            LibraryFiles.Should().BeEquivalentTo("pc/unknown.exe", "ps2/Folder.iso/file.bin");
        }

        // Its files are on a disk that is not plugged in
        [Test]
        public void should_do_nothing_when_the_folder_of_the_platform_cannot_be_used([Values] bool isMissing)
        {
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            if (isMissing)
            {
                Directory.Delete(GetPath("ps2"));
            }

            DeleteGames(false, Hades);

            Directory.Exists(GetPath("ps2")).Should().Be(!isMissing);
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("Hades (2020)", true, "Hades (2020)/dlc/another.iso", false)]
        [TestCase("Hades (2020)/dlc/another.iso", false, "Hades (2020)", true)]
        public void should_never_delete_what_belongs_to_another_file_too(string path, bool isFolder, string otherPath, bool otherIsFolder)
        {
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/dlc/another.iso", "ps2/Hades (2020).iso");
            GivenLinked(Hades, "pc/" + path, isFolder);
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenLinked(Celeste, "pc/" + otherPath, otherIsFolder);

            DeleteGames(Hades);

            LibraryFiles.Should().BeEquivalentTo("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/dlc/another.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        // The answer must not change with the subscriber that comes first
        [Test]
        public void should_give_the_same_answer_whether_the_rows_are_deleted_or_not([Values] bool areRowsDeleted)
        {
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/dlc/dlc.iso");
            GivenLinked(Hades, "pc/Hades (2020)", true);
            GivenLinked(Hades, "pc/Hades (2020)/dlc/dlc.iso");

            DeleteGames(areRowsDeleted, Hades);

            LibraryFiles.Should().HaveCount(2);
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_only_delete_on_its_own_platform_a_name_that_two_platforms_have()
        {
            GivenFiles("pc/Hades (2020).iso", "ps2/Hades (2020).iso");
            GivenLinked(Hades, "pc/Hades (2020).iso");
            GivenLinked(Celeste, "ps2/Hades (2020).iso");

            DeleteGames(Hades);

            LibraryFiles.Should().Equal("ps2/Hades (2020).iso");
        }

        [Test]
        public void should_never_delete_the_recycling_bin()
        {
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/bin/old.iso");
            GivenLinked(Hades, "pc/Hades (2020)", true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath("pc/Hades (2020)/bin"));

            DeleteGames(Hades);

            LibraryFiles.Should().BeEquivalentTo("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/bin/old.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_only_delete_the_link_to_a_folder([Values] bool hasBin, [Values] bool isInsideTheElement)
        {
            GivenRecycleBin(hasBin);

            var target = Path.Combine(TempFolder, "elsewhere");
            var link = GetPath(isInsideTheElement ? "pc/Hades (2020)/link" : "pc/link");

            Write(Path.Combine(target, "hades.exe"));
            GivenFiles("pc/Hades (2020)/other.txt");
            CreateFolderLink(link, target);
            GivenLinked(Hades, isInsideTheElement ? "pc/Hades (2020)" : "pc/link", true);

            DeleteGames(Hades);

            Directory.Exists(link).Should().BeFalse();
            GetFiles(target).Should().Equal("hades.exe");
            File.Exists(GetPath("pc/Hades (2020)/other.txt")).Should().Be(!isInsideTheElement);
        }

        [Test]
        public void should_only_delete_the_link_to_a_file([Values] bool hasBin)
        {
            PosixOnly();
            GivenRecycleBin(hasBin);

            var target = Write(Path.Combine(TempFolder, "elsewhere.iso"), "game");

            File.CreateSymbolicLink(GetPath("ps2/Hades (2020).iso"), target);
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            DeleteGames(Hades);

            File.Exists(GetPath("ps2/Hades (2020).iso")).Should().BeFalse();
            File.ReadAllText(target).Should().Be("game");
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
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/bin/old.iso");
            GivenLinked(Hades, "pc/Hades (2020)", true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath("pc/Hades (2020)/bin"));

            DeleteGames(Hades);

            target.Logs.Should().ContainSingle(log => log.StartsWith("Warn") && log.Contains(GetPath("pc/Hades (2020)")) && log.Contains("recycling bin"));
        }
    }
}
