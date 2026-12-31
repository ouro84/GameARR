using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class DiskElementServiceFixture : CoreTest<DiskElementService>
    {
        private string _folder;
        private string _libraryFolder;
        private string _gameFolder;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _folder = Path.Combine(TempFolder, "downloads", "Release");
            _libraryFolder = Path.Combine(TempFolder, "library");
            _gameFolder = Path.Combine(_libraryFolder, "Game");

            Mocker.GetMock<IGameService>().Setup(s => s.GetAllGamePaths()).Returns(new Dictionary<int, string> { { 1, _gameFolder } });
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = _libraryFolder }]);
        }

        private void GivenFiles(params string[] files)
        {
            foreach (var file in files)
            {
                var path = GetPath(file);

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, file);
            }
        }

        private string GetPath(string file)
        {
            return Path.Combine(_folder, Path.Combine(file.Split('/')));
        }

        [TestCase("ps2", "sh2.iso", "sh2.iso", "sh2.nfo", "sh2.sfv", "read.txt", "site.url", "cover.jpg")]
        [TestCase("ps2", "sh2.iso", "sh2.iso", "Sample/sample.iso")]
        [TestCase("ps2", "disc/sh2.iso", "disc/sh2.iso", "disc/cover.png")]
        [TestCase("snes", "smw.sfc", "smw.sfc", "smw.nfo")]
        [TestCase("snes", "smw.zip", "smw.zip")]
        [TestCase("pc", "setup.exe", "setup.exe", "game.nfo")]
        [TestCase("pc", "game.iso", "game.iso", "game.nfo")]
        [TestCase(null, "smw.sfc", "smw.sfc", "smw.nfo")]
        public void should_find_the_only_file_of_a_game(string platformKey, string expected, params string[] files)
        {
            GivenFiles(files);

            var element = Subject.Find(_folder, platformKey);

            element.Rejection.Should().BeNull();
            element.IsFolder.Should().BeFalse();
            element.Path.Should().Be(GetPath(expected));
        }

        [TestCase("ps1", "ff7.cue", "ff7.bin")]
        [TestCase("ps1", "ff7.cue", "ff7 (Track 1).bin", "ff7 (Track 2).bin")]
        [TestCase("ps1", "ff7 (Disc 1).chd", "ff7 (Disc 2).chd", "ff7.m3u")]
        [TestCase("ps2", "sh2.cue", "sh2.bin")]
        [TestCase("dreamcast", "game.gdi", "track01.bin", "track02.raw")]
        [TestCase("pc", "setup.exe", "setup-1.bin")]
        [TestCase("pc", "bin/game.exe", "data/readme.txt")]
        [TestCase("pc", "game.exe", "data.zip")]
        [TestCase(null, "game.exe", "data.pak")]
        public void should_find_the_whole_folder_of_a_game(string platformKey, params string[] files)
        {
            GivenFiles(files);

            var element = Subject.Find(_folder, platformKey);

            element.Rejection.Should().BeNull();
            element.IsFolder.Should().BeTrue();
            element.Path.Should().Be(_folder);
        }

        [TestCase("ps2", ImportRejectionReason.ArchiveFile, "sh2.rar", "sh2.r00", "sh2.nfo")]
        [TestCase("ps2", ImportRejectionReason.ArchiveFile, "sh2.zip")]
        [TestCase("ps2", ImportRejectionReason.ArchiveFile, "sh2.7z.001", "sh2.7z.002")]
        [TestCase("pc", ImportRejectionReason.ArchiveFile, "game.zip")]
        [TestCase("ps2", ImportRejectionReason.NoGameFile, "sh2.nfo")]
        [TestCase("ps2", ImportRejectionReason.NoGameFile, "sh2.cue")]
        [TestCase("snes", ImportRejectionReason.NoGameFile, "game.iso")]
        [TestCase("pc", ImportRejectionReason.NoGameFile, "game.nfo", "cover.jpg")]
        [TestCase("pc", ImportRejectionReason.NoGameFile, "Sample/sample.exe")]
        [TestCase(null, ImportRejectionReason.NoGameFile, "game.nfo")]
        public void should_refuse_a_folder_without_a_game(string platformKey, ImportRejectionReason reason, params string[] files)
        {
            GivenFiles(files);

            var element = Subject.Find(_folder, platformKey);

            element.Rejection.Reason.Should().Be(reason);
            element.Rejection.Message.Should().NotBeNullOrWhiteSpace();
        }

        [TestCase("ps2")]
        [TestCase("pc")]
        [TestCase(null)]
        public void should_never_take_an_interrupted_import_for_a_game(string platformKey)
        {
            GivenFiles(".importing-0123456789abcdef/Hades/game.iso", "game.iso");

            Subject.Find(_folder, platformKey).Rejection.Reason.Should().Be(ImportRejectionReason.InvalidFilePath);
            Subject.GetCandidates(_folder).Should().Equal(GetPath("game.iso"));
        }

        [Test]
        public void should_refuse_an_empty_folder()
        {
            Directory.CreateDirectory(_folder);

            Subject.Find(_folder, "pc").Rejection.Reason.Should().Be(ImportRejectionReason.NoGameFile);
        }

        [TestCase("ps2", "sh2.iso", "ISO")]
        [TestCase("ps2", "sh2.chd", "CHD")]
        [TestCase("pc", "game.iso", null)]
        [TestCase("ps1", "ff7.cue", "BIN/CUE", "ff7.bin")]
        public void should_read_the_format_from_the_files(string platformKey, string file, string expected, params string[] otherFiles)
        {
            GivenFiles([file, .. otherFiles]);

            Subject.Find(_folder, platformKey).Format.Should().Be(expected);
        }

        [TestCase("ps2", "sh2.iso", null)]
        [TestCase("ps2", "sh2.sfc", ImportRejectionReason.UnsupportedExtension)]
        [TestCase("ps2", "sh2.zip", ImportRejectionReason.ArchiveFile)]
        [TestCase("snes", "smw.zip", null)]
        [TestCase("ps1", "ff7.cue", ImportRejectionReason.UnsupportedExtension)]
        [TestCase("pc", "setup.exe", null)]
        [TestCase("pc", "readme.txt", ImportRejectionReason.UnsupportedExtension)]
        [TestCase(null, "smw.sfc", null)]
        [TestCase(null, "movie.mkv", ImportRejectionReason.UnsupportedExtension)]
        [TestCase("ps2", "._sh2.iso", ImportRejectionReason.InvalidFilePath)]
        public void should_check_a_single_file(string platformKey, string file, ImportRejectionReason? reason)
        {
            GivenFiles(file);

            var element = Subject.Find(GetPath(file), platformKey);

            element.IsFolder.Should().BeFalse();
            element.Path.Should().Be(GetPath(file));
            (element.Rejection?.Reason).Should().Be(reason);
        }

        [Test]
        public void should_refuse_a_game_folder_a_root_folder_and_their_parents()
        {
            _folder = _gameFolder;
            GivenFiles("game.exe", "data.bin");

            foreach (var path in new[] { _gameFolder, _gameFolder + Path.DirectorySeparatorChar, _libraryFolder, TempFolder })
            {
                foreach (var platformKey in new[] { "pc", "ps2", null })
                {
                    var element = Subject.Find(path, platformKey);

                    element.Rejection.Should().NotBeNull();
                    element.Rejection.Reason.Should().Be(ImportRejectionReason.GameFolder);
                }
            }
        }

        [Test]
        public void should_refuse_a_platform_folder_and_its_parents()
        {
            var platformFolder = Path.Combine(TempFolder, "games", "snes");

            GivenPlatformFolders(platformFolder);
            _folder = platformFolder;
            GivenFiles("game.exe", "data.bin");

            foreach (var path in new[] { platformFolder, platformFolder + Path.DirectorySeparatorChar, Path.Combine(TempFolder, "games") })
            {
                foreach (var platformKey in new[] { "pc", "snes", null })
                {
                    var element = Subject.Find(path, platformKey);

                    element.Rejection.Should().NotBeNull();
                    element.Rejection.Reason.Should().Be(ImportRejectionReason.GameFolder);
                }
            }
        }

        [Test]
        public void should_never_allow_the_removal_of_an_element_that_holds_a_platform_folder()
        {
            var game = new Game { Path = _gameFolder };

            GivenPlatformFolders(Path.Combine(_gameFolder, "PC", "snes"));

            Subject.CanRemove(game, Path.Combine(_gameFolder, "PC")).Should().BeFalse();
            Subject.CanRemove(game, Path.Combine(_gameFolder, "PC", "snes")).Should().BeFalse();
            Subject.CanRemove(game, Path.Combine(_gameFolder, "PC", "snes2")).Should().BeTrue();
        }

        // The folder of a platform may hold the folders of its games: their elements are still read and removed
        [Test]
        public void should_accept_an_element_of_a_game_inside_a_platform_folder()
        {
            GivenPlatformFolders(_libraryFolder);
            _folder = Path.Combine(_gameFolder, "PC", "Game");
            GivenFiles("game.exe", "data.bin");

            Subject.Find(_folder, "pc").Rejection.Should().BeNull();
            Subject.CanRemove(new Game { Path = _gameFolder }, _folder).Should().BeTrue();
        }

        [Test]
        public void should_accept_a_folder_inside_a_game_folder()
        {
            _folder = Path.Combine(_gameFolder, "PC", "Game");
            GivenFiles("game.exe", "data.bin");

            Subject.Find(_folder, "pc").Rejection.Should().BeNull();
        }

        [Test]
        public void should_read_the_platform_from_the_name()
        {
            _folder = Path.Combine(TempFolder, "downloads", "[PS2] Silent Hill 2 [EU] ISO");
            GivenFiles("sh2.iso", "extra.dat");

            Subject.FindByName(_folder).Path.Should().Be(GetPath("sh2.iso"));
        }

        [TestCase(true, "a.nfo", "Sample/a.iso", "cover.jpg", ".DS_Store")]
        [TestCase(false, "a.nfo", "a.sbi")]
        [TestCase(false, "a.nfo", "a.iso")]
        [TestCase(false, "docs/manual.txt")]
        [TestCase(false, "a.rar")]
        public void should_only_allow_the_deletion_of_known_accessories(bool expected, params string[] files)
        {
            GivenFiles(files);

            Subject.HoldsOnlyAccessories(_folder).Should().Be(expected);
        }

        [Test]
        public void should_list_folders_and_game_files()
        {
            GivenFiles("a.iso", "a.nfo", "b.sfc", "Folder/c.iso", ".importing-0123456789abcdef/d.iso", "@eaDir/e.iso");

            Subject.GetCandidates(_folder).Select(Path.GetFileName).Should().BeEquivalentTo("a.iso", "b.sfc", "Folder");
            Subject.GetCandidateFiles(_folder).Select(Path.GetFileName).Should().BeEquivalentTo("a.iso", "b.sfc");
        }
    }
}
