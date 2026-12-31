using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.DiskScanServiceTests
{
    [TestFixture]
    public class ScanGameFolderFixture : CoreTest<DiskScanService>
    {
        private Game _game;
        private List<ContentFile> _gameFiles;
        private List<string> _scannedPaths;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            var rootFolder = Path.Combine(TempFolder, "library");

            _game = new Game { Id = 1, Title = "Hades", Path = Path.Combine(rootFolder, "Hades") };
            _gameFiles = [];
            _scannedPaths = null;

            Directory.CreateDirectory(_game.Path);

            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(rootFolder);
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = rootFolder }]);

            Mocker.GetMock<IGameService>().Setup(s => s.GetAllGamePaths()).Returns(new Dictionary<int, string> { { 1, _game.Path } });

            Mocker.GetMock<IContentService>().Setup(s => s.GetContentByGame(1)).Returns([new Content { PlatformId = 5 }, new Content { PlatformId = 6 }]);

            GivenPlatform(5, "pc", "PC");
            GivenPlatform(6, "ps2", "PS2");

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGame(1)).Returns(() => _gameFiles);
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFolderPaths(_game))
                  .Returns(() => _gameFiles.Where(f => f.IsFolder).Select(f => Path.Combine(_game.Path, f.RelativePath)).ToList());

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), _game, false))
                  .Returns<List<string>, Game, bool>((paths, game, filter) =>
                  {
                      _scannedPaths = paths.Select(path => Path.GetRelativePath(_game.Path, path).Replace('\\', '/')).ToList();

                      return [];
                  });

            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());
        }

        private void GivenPlatform(int id, string key, string folderName)
        {
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(id)).Returns(new Platform { Id = id, Key = key });
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.BuildPortPath(_game, id)).Returns(Path.Combine(_game.Path, folderName));
        }

        private void GivenFiles(params string[] files)
        {
            foreach (var file in files)
            {
                var path = Path.Combine(_game.Path, Path.Combine(file.Split('/')));

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, file);
            }
        }

        private void GivenLinked(string path, bool isFolder, long size = 0)
        {
            _gameFiles.Add(new ContentFile { Id = _gameFiles.Count + 1, IsFolder = isFolder, RelativePath = Path.Combine(path.Split('/')), Size = size });
        }

        private bool FileExists(string file)
        {
            return File.Exists(Path.Combine(_game.Path, Path.Combine(file.Split('/'))));
        }

        [Test]
        public void should_take_each_child_of_a_port_folder_for_one_game()
        {
            GivenFiles("PC/Hades-TENOKE/hades.exe",
                "PC/Hades-TENOKE/data/one.bin",
                "PS2/[PS2] Hades [EU] ISO/hades.iso",
                "PS2/[PS2] Hades [EU] ISO/hades.nfo",
                "PS2/Hades.iso");

            Subject.Scan(_game);

            _scannedPaths.Should().BeEquivalentTo("PC/Hades-TENOKE", "PS2/[PS2] Hades [EU] ISO/hades.iso", "PS2/Hades.iso");
        }

        [Test]
        public void should_never_propose_the_content_of_a_linked_folder()
        {
            GivenFiles("PC/Hades/hades.exe", "PC/Hades/data/one.iso", "PC/Hades/data/two.iso", "PC/Other/other.exe");
            GivenLinked("PC/Hades", true);

            Subject.Scan(_game);

            _scannedPaths.Should().Equal("PC/Other/other.exe");
        }

        [Test]
        public void should_find_a_game_next_to_a_linked_file_outside_of_a_port_folder()
        {
            GivenFiles("Old/Hades.iso", "Old/Hades II.iso");
            GivenLinked("Old/Hades.iso", false);

            Subject.Scan(_game);

            _scannedPaths.Should().Equal("Old/Hades II.iso");
        }

        [Test]
        public void should_not_propose_what_is_not_a_game()
        {
            GivenFiles("PS2/Hades.sfc", "PS2/Archive/hades.rar", "PS2/Notes/readme.txt", "PS2/cover.jpg", "game.nfo");

            Subject.Scan(_game);

            _scannedPaths.Should().BeEmpty();
        }

        [Test]
        public void should_not_scan_hidden_folders_and_system_files()
        {
            GivenFiles(".importing-0123456789abcdef/hades.iso",
                "PC/.importing-0123456789abcdef/hades.exe",
                "PC/@eaDir/hades.exe",
                "PC/#recycle/hades.exe",
                "PC/.@__thumb/hades.exe",
                "PC/.AppleDouble/hades.exe",
                "PS2/._Hades.iso",
                "PS2/.DS_Store",
                "PS2/Hades.iso");

            Subject.Scan(_game);

            _scannedPaths.Should().Equal("PS2/Hades.iso");
        }

        [Test]
        public void should_scan_a_game_whose_folder_starts_with_a_period()
        {
            _game.Path = Path.Combine(TempFolder, "library", ".hack");
            GivenPlatform(5, "pc", "PC");
            GivenPlatform(6, "ps2", "PS2");
            GivenFiles("PS2/hack.iso");

            Subject.Scan(_game);

            _scannedPaths.Should().Equal("PS2/hack.iso");
        }

        [Test]
        public void should_update_the_size_of_a_folder_from_all_its_files()
        {
            GivenFiles("PC/Hades/hades.exe", "PC/Hades/data/one.bin");
            GivenLinked("PC/Hades", true, 1);

            Subject.Scan(_game);

            _gameFiles.Single().Size.Should().Be("PC/Hades/hades.exe".Length + "PC/Hades/data/one.bin".Length);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.Is<List<ContentFile>>(l => l.Count == 1)), Times.Once());
        }

        [Test]
        public void should_only_remove_the_empty_folders_outside_of_a_game()
        {
            Mocker.GetMock<IConfigService>().Setup(s => s.DeleteEmptyFolders).Returns(true);

            GivenFiles("PC/Hades/hades.exe");
            GivenLinked("PC/Hades", true);
            Directory.CreateDirectory(Path.Combine(_game.Path, "PC", "Hades", "saves"));
            Directory.CreateDirectory(Path.Combine(_game.Path, "PS2", "empty"));

            Subject.Scan(_game);

            Directory.Exists(Path.Combine(_game.Path, "PC", "Hades", "saves")).Should().BeTrue();
            Directory.Exists(Path.Combine(_game.Path, "PS2")).Should().BeFalse();
            FileExists("PC/Hades/hades.exe").Should().BeTrue();
        }

        [Test]
        public void should_keep_the_game_of_an_interrupted_import_and_never_propose_it()
        {
            Mocker.GetMock<IConfigService>().Setup(s => s.DeleteEmptyFolders).Returns(true);

            GivenFiles("PC/.importing-0123456789abcdef/Hades/hades.exe", "PC/Hades (2020)/one.exe", "PC/Hades (2020)/two.exe");
            Directory.CreateDirectory(Path.Combine(_game.Path, "PC", ".importing-0123456789abcdef", "Hades", "saves"));

            Subject.Scan(_game);

            _scannedPaths.Should().Equal("PC/Hades (2020)");
            FileExists("PC/.importing-0123456789abcdef/Hades/hades.exe").Should().BeTrue();
            Directory.Exists(Path.Combine(_game.Path, "PC", ".importing-0123456789abcdef", "Hades", "saves")).Should().BeTrue();
        }

        [Test]
        public void should_put_abandoned_games_back_before_the_records_are_cleaned()
        {
            var isRecovered = false;

            Mocker.GetMock<IAbandonedElementService>().Setup(s => s.Recover(_game)).Callback(() => isRecovered = true);
            Mocker.GetMock<IMediaFileTableCleanupService>().Setup(s => s.Clean(_game)).Callback(() => isRecovered.Should().BeTrue());

            Subject.Scan(_game);

            Mocker.GetMock<IMediaFileTableCleanupService>().Verify(v => v.Clean(_game), Times.Once());
        }

        [Test]
        public void should_publish_the_end_of_the_scan()
        {
            Subject.Scan(_game);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<GameScannedEvent>(c => c.Game == _game)), Times.Once());
        }
    }
}
