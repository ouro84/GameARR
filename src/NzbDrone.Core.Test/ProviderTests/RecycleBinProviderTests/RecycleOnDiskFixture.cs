using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ProviderTests.RecycleBinProviderTests
{
    // What remains on disk, on real files
    [TestFixture]
    public class RecycleOnDiskFixture : CoreTest<RecycleBinProvider>
    {
        private string _bin;
        private string _library;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _bin = Path.Combine(TempFolder, "bin");
            _library = Path.Combine(TempFolder, "library");
            Directory.CreateDirectory(_bin);
            Directory.CreateDirectory(_library);

            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(_bin);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBinCleanupDays).Returns(7);
            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
        }

        private void GivenNoRecycleBin()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns("");
        }

        private static string Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);

            return path;
        }

        private string GivenFolderGame(string name, string text)
        {
            var folder = Path.Combine(_library, name);

            Write(Path.Combine(folder, "game.exe"), text);
            Write(Path.Combine(folder, "data", "level.bin"), text);
            Directory.CreateDirectory(Path.Combine(folder, "saves"));

            return folder;
        }

        private static void VerifyFolderGame(string folder, string text)
        {
            File.ReadAllText(Path.Combine(folder, "game.exe")).Should().Be(text);
            File.ReadAllText(Path.Combine(folder, "data", "level.bin")).Should().Be(text);
            Directory.Exists(Path.Combine(folder, "saves")).Should().BeTrue();
        }

        private static void SetAge(string path, int days)
        {
            var date = DateTime.UtcNow.AddDays(-days);

            foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            {
                File.SetLastWriteTimeUtc(file, date);
            }

            foreach (var folder in Directory.GetDirectories(path, "*", SearchOption.AllDirectories).Append(path))
            {
                Directory.SetLastWriteTimeUtc(folder, date);
            }
        }

        [Test]
        public void should_delete_a_file_and_a_folder_without_a_recycling_bin()
        {
            GivenNoRecycleBin();

            Subject.Delete(Write(Path.Combine(_library, "game.iso"), "game")).Should().BeNull();
            Subject.Delete(GivenFolderGame("Hades", "game")).Should().BeNull();

            Directory.GetFileSystemEntries(_library).Should().BeEmpty();
        }

        // The name of its platform and the date of its deletion tell where it comes from
        [Test]
        public void should_keep_an_element_in_a_folder_of_its_own()
        {
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetFolders()).Returns([new PlatformFolder { PlatformId = 1, PlatformKey = "ps2", Path = _library }]);

            var path = Subject.Delete(Write(Path.Combine(_library, "game.iso"), "game"));

            Path.GetFileName(path).Should().Be("game.iso");
            Path.GetFileName(Path.GetDirectoryName(path)).Should().MatchRegex(@"^ps2 \d{4}-\d{2}-\d{2} \d{2}-\d{2}-\d{2}$");
            Path.GetDirectoryName(Path.GetDirectoryName(path)).Should().Be(_bin);
            File.ReadAllText(path).Should().Be("game");
            Directory.GetFileSystemEntries(_library).Should().BeEmpty();
        }

        [Test]
        public void should_never_mix_two_games_with_the_same_name()
        {
            var firstFolder = Subject.Delete(GivenFolderGame("Hades v1.2", "first"));
            var secondFolder = Subject.Delete(GivenFolderGame("Hades v1.2", "second"));
            var firstFile = Subject.Delete(Write(Path.Combine(_library, "game.iso"), "first"));
            var secondFile = Subject.Delete(Write(Path.Combine(_library, "game.iso"), "second"));

            VerifyFolderGame(firstFolder, "first");
            VerifyFolderGame(secondFolder, "second");
            File.ReadAllText(firstFile).Should().Be("first");
            File.ReadAllText(secondFile).Should().Be("second");
            Path.GetFileName(secondFolder).Should().Be("Hades v1.2");
            Path.GetFileName(secondFile).Should().Be("game.iso");
            Directory.GetDirectories(_bin).Should().HaveCount(4);
        }

        [Test]
        public void should_refuse_a_folder_that_holds_the_recycling_bin()
        {
            var folder = GivenFolderGame("Hades", "game");
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(Path.Combine(folder, "bin"));

            Assert.Throws<RecycleBinException>(() => Subject.Delete(folder));

            VerifyFolderGame(folder, "game");
        }

        private string GetPath(string path)
        {
            return Path.Combine(TempFolder, Path.Combine(path.Split('/')));
        }

        private string GivenPlatformFolderWithOldGames()
        {
            var folder = GetPath("games/snes");

            Write(Path.Combine(folder, "Chrono Trigger (1995).sfc"), "game");
            Write(Path.Combine(folder, "bin", "game.exe"), "game");
            Write(Path.Combine(folder, "bin", "data", "level.bin"), "game");
            Directory.CreateDirectory(Path.Combine(folder, "bin", "saves"));
            SetAge(GetPath("games"), 1000);
            GivenPlatformFolders(folder);

            return folder;
        }

        private static void VerifyPlatformFolder(string folder)
        {
            File.ReadAllText(Path.Combine(folder, "Chrono Trigger (1995).sfc")).Should().Be("game");
            VerifyFolderGame(Path.Combine(folder, "bin"), "game");
        }

        // The settings refuse it, but the database may already hold it
        [TestCase("games/snes")]
        [TestCase("games/snes/bin")]
        [TestCase("games")]
        public void should_never_empty_a_recycling_bin_that_overlaps_a_platform_folder(string bin)
        {
            var folder = GivenPlatformFolderWithOldGames();
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath(bin));

            Subject.Empty();

            VerifyPlatformFolder(folder);
            ExceptionVerification.ExpectedErrors(1);
        }

        [TestCase("games/snes")]
        [TestCase("games/snes/bin")]
        [TestCase("games")]
        public void should_never_clean_up_a_recycling_bin_that_overlaps_a_platform_folder(string bin)
        {
            var folder = GivenPlatformFolderWithOldGames();
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath(bin));

            Subject.Execute(new CleanUpRecycleBinCommand());

            VerifyPlatformFolder(folder);
            ExceptionVerification.ExpectedErrors(1);
        }

        [TestCase("games/snes")]
        [TestCase("games/snes/bin")]
        [TestCase("games")]
        public void should_not_delete_anything_when_the_recycling_bin_overlaps_a_platform_folder(string bin)
        {
            var folder = GivenPlatformFolderWithOldGames();
            var game = GivenFolderGame("Hades", "game");
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath(bin));

            Assert.Throws<RecycleBinException>(() => Subject.Delete(game));

            VerifyFolderGame(game, "game");
            VerifyPlatformFolder(folder);
            ExceptionVerification.ExpectedErrors(1);
        }

        [TestCase("games/snes", true)]
        [TestCase("games/snes", false)]
        [TestCase("games", true)]
        [TestCase("games", false)]
        public void should_never_delete_a_platform_folder_nor_what_holds_it(string path, bool hasBin)
        {
            if (!hasBin)
            {
                GivenNoRecycleBin();
            }

            var folder = GivenPlatformFolderWithOldGames();

            Assert.Throws<RecycleBinException>(() => Subject.Delete(GetPath(path)));

            VerifyPlatformFolder(folder);
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_still_use_a_recycling_bin_whose_name_starts_like_a_platform_folder()
        {
            var folder = GivenPlatformFolderWithOldGames();
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(GetPath("games/snes2"));

            var path = Subject.Delete(Path.Combine(folder, "Chrono Trigger (1995).sfc"));

            File.Exists(path).Should().BeTrue();
            Subject.Empty();
            Directory.GetFileSystemEntries(GetPath("games/snes2")).Should().BeEmpty();
            VerifyFolderGame(Path.Combine(folder, "bin"), "game");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_put_a_game_back(bool hasBin)
        {
            if (!hasBin)
            {
                GivenNoRecycleBin();
            }

            var folder = GivenFolderGame("Hades", "game");
            var element = Subject.Remove(folder);

            Directory.Exists(folder).Should().BeFalse();
            Subject.PutBack(element).Should().BeTrue();

            VerifyFolderGame(folder, "game");
            Directory.GetFileSystemEntries(_library).Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_not_put_a_game_back_over_another_one(bool hasBin)
        {
            if (!hasBin)
            {
                GivenNoRecycleBin();
            }

            var folder = GivenFolderGame("Hades", "game");
            var element = Subject.Remove(folder);

            GivenFolderGame("Hades", "another game");
            Subject.PutBack(element).Should().BeFalse();

            VerifyFolderGame(folder, "another game");
            VerifyFolderGame(element.RecycleBinPath ?? element.AsidePath, "game");
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_keep_a_recent_folder_whose_files_are_old()
        {
            var folder = GivenFolderGame("Hades", "game");

            SetAge(folder, 1000);

            var path = Subject.Delete(folder);

            Subject.Cleanup();

            VerifyFolderGame(path, "game");
        }

        [Test]
        public void should_keep_a_recent_file_whose_date_is_old()
        {
            var file = Write(Path.Combine(_library, "game.iso"), "game");
            var date = DateTime.UtcNow.AddDays(-1000);

            File.SetLastWriteTimeUtc(file, date);

            var path = Subject.Delete(file);
            var otherPath = Subject.Delete(Write(Path.Combine(_library, "other.iso"), "game"));

            Subject.Cleanup();

            // The file may be a hard link to a seeding torrent
            File.GetLastWriteTimeUtc(path).Should().BeCloseTo(date, TimeSpan.FromSeconds(2));
            File.Exists(otherPath).Should().BeTrue();
        }

        [Test]
        public void should_only_delete_what_has_expired()
        {
            var oldPaths = new[] { Subject.Delete(GivenFolderGame("Old", "old")), Subject.Delete(Write(Path.Combine(_library, "old.iso"), "old")) };

            oldPaths.Select(Path.GetDirectoryName).ToList().ForEach(folder => SetAge(folder, 8));

            var recentPath = Subject.Delete(GivenFolderGame("Recent", "recent"));

            SetAge(Path.GetDirectoryName(recentPath), 6);

            Subject.Cleanup();

            VerifyFolderGame(recentPath, "recent");
            Directory.GetFileSystemEntries(_bin).Should().Equal(Path.GetDirectoryName(recentPath));
        }

        [Test]
        public void should_not_delete_anything_when_the_cleanup_is_disabled()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBinCleanupDays).Returns(0);

            var path = Subject.Delete(GivenFolderGame("Old", "old"));

            SetAge(_bin, 1000);
            Subject.Cleanup();

            VerifyFolderGame(path, "old");
        }

        [Test]
        public void should_do_nothing_when_no_recycling_bin_is_configured()
        {
            var path = GivenFolderGame("Hades", "game");

            SetAge(path, 1000);
            GivenNoRecycleBin();
            Subject.Cleanup();

            VerifyFolderGame(path, "game");
        }
    }
}
