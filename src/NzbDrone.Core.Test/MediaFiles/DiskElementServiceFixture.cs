using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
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
        private List<ContentFile> _files;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _folder = Path.Combine(TempFolder, "downloads", "Release");
            _libraryFolder = Path.Combine(TempFolder, "library");
            _gameFolder = Path.Combine(_libraryFolder, "Game");
            _files = [];

            Mocker.GetMock<IGameService>().Setup(s => s.GetAllGamePaths()).Returns(new Dictionary<int, string> { { 1, _gameFolder } });
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = _libraryFolder }]);
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByGameIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _files.Where(f => ids.Contains(f.GameId)).ToList());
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

        private ContentFile GivenLinked(int id, int gameId, string gameFolder, string relativePath)
        {
            return new ContentFile
            {
                Id = id,
                GameId = gameId,
                Game = new Game { Id = gameId, Path = gameFolder },
                RelativePath = Path.Combine(relativePath.Split('/'))
            };
        }

        private void VerifyRefused(ContentFile file, string reason)
        {
            Subject.CanRemove(file, out var refusal).Should().BeFalse();
            refusal.Should().Contain(reason);
        }

        private void VerifyAccepted(ContentFile file)
        {
            Subject.CanRemove(file, out var refusal).Should().BeTrue();
            refusal.Should().BeNull();
        }

        [Test]
        public void should_never_allow_the_removal_of_an_element_that_holds_a_platform_folder()
        {
            GivenPlatformFolders(Path.Combine(_gameFolder, "PC", "snes"));

            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PC"), "platform");
            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PC/snes"), "platform");
            VerifyAccepted(GivenLinked(1, 1, _gameFolder, "PC/snes2"));
        }

        [Test]
        public void should_never_allow_the_removal_of_an_element_that_holds_another_game_or_a_root_folder()
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(new Dictionary<int, string> { { 1, _gameFolder }, { 2, Path.Combine(_gameFolder, "PC", "Another") } });
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = Path.Combine(_gameFolder, "PS2", "root") }]);

            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PC"), "game");
            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PC/Another"), "game");
            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PS2"), "root folder");
            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PS2/root"), "root folder");
            VerifyAccepted(GivenLinked(1, 1, _gameFolder, "PC/Another2"));
        }

        [Test]
        public void should_never_allow_the_removal_of_an_element_that_holds_the_recycling_bin()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(Path.Combine(_gameFolder, "PC", "bin") + Path.DirectorySeparatorChar);

            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PC"), "recycling bin");
            VerifyRefused(GivenLinked(1, 1, _gameFolder, "PC/bin"), "recycling bin");
            VerifyAccepted(GivenLinked(1, 1, _gameFolder, "PC/bin2"));
        }

        [TestCase("")]
        [TestCase(".")]
        [TestCase("..")]
        [TestCase("../Another")]
        [TestCase("PC/../../Another")]
        public void should_never_allow_the_removal_of_what_is_not_inside_the_game_folder(string relativePath)
        {
            VerifyRefused(GivenLinked(1, 1, _gameFolder, relativePath), "inside");
        }

        [Test]
        public void should_never_allow_a_removal_without_the_game_of_the_file()
        {
            var file = GivenLinked(1, 1, _gameFolder, "PC/Game");

            file.GameId = 2;
            VerifyRefused(file, "its game");

            file.Game = new LazyLoaded<Game>(null);
            VerifyRefused(file, "its game");

            file = GivenLinked(1, 1, "", "PC/Game");
            VerifyRefused(file, "no folder");
        }

        // The other file belongs to the same game, or to another one that shares the folder
        [TestCase("PC/Game", false)]
        [TestCase("PC", false)]
        [TestCase("PC/Game/dlc", false)]
        [TestCase("PC/Game/dlc/dlc.iso", false)]
        [TestCase("PC/Game2", true)]
        [TestCase("PC/Gam", true)]
        [TestCase("PS2/Game", true)]
        public void should_only_allow_the_removal_of_what_no_other_file_overlaps(string otherPath, bool expected)
        {
            var file = GivenLinked(1, 1, _gameFolder, "PC/Game");

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(new Dictionary<int, string> { { 1, _gameFolder }, { 2, _gameFolder } });

            foreach (var gameId in new[] { 1, 2 })
            {
                _files = [file, GivenLinked(2, gameId, _gameFolder, otherPath)];

                Subject.CanRemove(file, out var refusal).Should().Be(expected);

                if (!expected)
                {
                    refusal.Should().Contain("PC");
                }
            }
        }

        // A game folder may be inside the one of another game
        [Test]
        public void should_find_the_files_of_the_games_around_the_folder()
        {
            var file = GivenLinked(1, 1, _gameFolder, "PC/Game");

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(new Dictionary<int, string> { { 1, _gameFolder }, { 2, _libraryFolder } });

            _files = [file, GivenLinked(2, 2, _libraryFolder, "Game/PC")];
            VerifyRefused(file, "Game");

            _files = [file, GivenLinked(2, 2, _libraryFolder, "Other")];
            VerifyAccepted(file);
        }

        // It is nowhere on disk
        [Test]
        public void should_ignore_another_file_without_a_valid_path()
        {
            var file = GivenLinked(1, 1, _gameFolder, "PC/Game");

            _files = [file, GivenLinked(2, 1, _gameFolder, "")];

            VerifyAccepted(file);
        }

        // The folder of a platform may hold the folders of its games: their elements are still read and removed
        [Test]
        public void should_accept_an_element_of_a_game_inside_a_platform_folder()
        {
            GivenPlatformFolders(_libraryFolder);
            _folder = Path.Combine(_gameFolder, "PC", "Game");
            GivenFiles("game.exe", "data.bin");

            Subject.Find(_folder, "pc").Rejection.Should().BeNull();
            VerifyAccepted(GivenLinked(1, 1, _gameFolder, "PC/Game"));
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
