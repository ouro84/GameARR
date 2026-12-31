using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class DownloadedContentsImportServiceFixture : CoreTest<DownloadedContentsImportService>
    {
        private const string PcRelease = "[PC] Supraland-PLAZA";
        private const string Ps2Release = "[PS2] Silent Hill 2 [EU-MULTI] ISO";

        private Game _game;
        private string _dropFolder;
        private TrackedDownload _trackedDownload;
        private List<string> _importedPaths;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _game = new Game { Id = 1, Title = "Game", Path = Path.Combine(TempFolder, "library", "Game") };
            _dropFolder = Path.Combine(TempFolder, "drop");
            _importedPaths = [];

            Directory.CreateDirectory(_dropFolder);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(() => new Dictionary<int, string> { { _game.Id, _game.Path } });

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.All())
                  .Returns([new RootFolder { Path = Path.Combine(TempFolder, "library") }]);

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.FindByKey(It.IsAny<string>()))
                  .Returns<string>(key => new Platform { Key = key });

            GivenPlatformFolders();
            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());
            Mocker.SetConstant<IDownloadRemovalService>(Mocker.Resolve<DownloadRemovalService>());
            Mocker.SetConstant<IRejectedFileExtensionService>(Mocker.Resolve<RejectedFileExtensionService>());

            _trackedDownload = new TrackedDownload
            {
                DownloadItem = new DownloadClientItem { DownloadId = "sab1", Title = PcRelease, CanMoveFiles = true },
                RemoteContent = new RemoteContent { Game = _game },
                State = TrackedDownloadState.Downloading
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetGameMatch(It.IsAny<string>()))
                  .Returns(new FindGameResult(_game, GameMatchType.Title));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Game>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedContentInfo>(), It.IsAny<ParsedContentInfo>(), true))
                  .Returns<List<string>, Game, DownloadClientItem, ParsedContentInfo, ParsedContentInfo, bool>((paths, game, item, itemInfo, folderInfo, sceneSource) =>
                      paths.Select(path => new ImportDecision(new LocalContent { Path = path })).ToList());

            GivenImport(path => MoveToLibrary(path));
        }

        private void GivenUnknownGame()
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetGameMatch(It.IsAny<string>()))
                  .Returns(new FindGameResult(null, GameMatchType.Unknown));
        }

        private void GivenImport(Func<string, bool> import)
        {
            Mocker.GetMock<IImportApprovedContents>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((decisions, newDownload, item, mode) =>
                      decisions.Select(decision =>
                      {
                          _importedPaths.Add(decision.LocalContent.Path);

                          return import(decision.LocalContent.Path)
                              ? new ImportResult(decision)
                              : new ImportResult(decision, "Failed to import");
                      }).ToList());
        }

        private bool MoveToLibrary(string path)
        {
            var target = Path.Combine(_game.Path, Path.GetFileName(path));

            Directory.CreateDirectory(_game.Path);

            if (Directory.Exists(path))
            {
                Directory.Move(path, target);
            }
            else
            {
                File.Move(path, target);
            }

            return true;
        }

        private string GivenFiles(string folder, params string[] files)
        {
            var path = Path.Combine(_dropFolder, folder);

            foreach (var file in files)
            {
                var filePath = Path.Combine(path, file);

                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                File.WriteAllText(filePath, file);
            }

            return path;
        }

        private void GivenDownloadOf(string platformKey)
        {
            _trackedDownload.RemoteContent.Platform = new Platform { Key = platformKey };

            Mocker.GetMock<ITrackedDownloadService>()
                  .Setup(s => s.Find(_trackedDownload.DownloadItem.DownloadId))
                  .Returns(_trackedDownload);
        }

        private List<ImportResult> ProcessDownload(string path, ImportMode importMode = ImportMode.Auto)
        {
            return Subject.ProcessPath(path, importMode, _game, _trackedDownload.DownloadItem);
        }

        private static ImportRejectionReason ReasonOf(List<ImportResult> results)
        {
            results.Single().Result.Should().Be(ImportResultType.Rejected);

            return results.Single().ImportDecision.Rejections.Single().Reason;
        }

        [Test]
        public void should_import_each_folder_and_each_file_of_the_root_folder()
        {
            var folder = GivenFiles(PcRelease, "setup.exe", "data.bin");
            var file = Path.Combine(GivenFiles("", "Super Mario World.sfc", "readme.txt"), "Super Mario World.sfc");

            Subject.ProcessRootFolder(new DirectoryInfo(_dropFolder));

            _importedPaths.Should().BeEquivalentTo(folder, file);
            File.Exists(Path.Combine(_dropFolder, "readme.txt")).Should().BeTrue();
        }

        [TestCase("_UNPACK_")]
        [TestCase("_FAILED_")]
        [TestCase("")]
        public void should_search_for_game_using_clean_folder_name(string prefix)
        {
            GivenFiles(prefix + PcRelease, "setup.exe", "data.bin");

            Subject.ProcessRootFolder(new DirectoryInfo(_dropFolder));

            Mocker.GetMock<IParsingService>().Verify(v => v.GetGameMatch(PcRelease), Times.Once());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_skip_if_file_is_in_use_by_another_process(bool isFolder)
        {
            WindowsOnly();

            var folder = GivenFiles(PcRelease, "setup.exe", "data.bin");
            var file = Path.Combine(folder, "data.bin");

            using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                ReasonOf(Subject.ProcessPath(isFolder ? folder : file)).Should().Be(ImportRejectionReason.FileLocked);
            }

            _importedPaths.Should().BeEmpty();
            File.Exists(file).Should().BeTrue();
        }

        [Test]
        public void should_return_importresult_on_unknown_game()
        {
            GivenUnknownGame();

            var file = Path.Combine(GivenFiles("", "file.iso"), "file.iso");
            var result = Subject.ProcessPath(file);

            ReasonOf(result).Should().Be(ImportRejectionReason.UnknownGame);
            result.Single().ImportDecision.LocalContent.Path.Should().Be(file);
            _importedPaths.Should().BeEmpty();
        }

        [Test]
        public void should_never_import_a_folder_that_holds_a_game_folder_or_a_root_folder()
        {
            Directory.CreateDirectory(_game.Path);
            File.WriteAllText(Path.Combine(_game.Path, "game.iso"), "game");

            foreach (var path in new[] { _game.Path, Path.Combine(TempFolder, "library"), TempFolder })
            {
                ReasonOf(ProcessDownload(path)).Should().Be(ImportRejectionReason.GameFolder);
            }

            _importedPaths.Should().BeEmpty();
            File.Exists(Path.Combine(_game.Path, "game.iso")).Should().BeTrue();
        }

        [TestCase("drop/Release")]
        [TestCase("drop/Release/snes")]
        [TestCase("drop")]
        public void should_never_import_nor_delete_a_download_that_overlaps_a_platform_folder(string platformFolder)
        {
            GivenPlatformFolders(Path.Combine(TempFolder, Path.Combine(platformFolder.Split('/'))));

            var folder = GivenFiles("Release", "sh2.iso", "sh2.nfo");

            ReasonOf(ProcessDownload(folder, ImportMode.Move)).Should().Be(ImportRejectionReason.GameFolder);

            _importedPaths.Should().BeEmpty();
            File.Exists(Path.Combine(folder, "sh2.iso")).Should().BeTrue();
            File.Exists(Path.Combine(folder, "sh2.nfo")).Should().BeTrue();
        }

        [Test]
        public void should_never_import_a_file_that_is_in_a_platform_folder()
        {
            GivenPlatformFolders(_dropFolder);

            var file = Path.Combine(GivenFiles("", "sh2.iso"), "sh2.iso");

            ReasonOf(ProcessDownload(file, ImportMode.Move)).Should().Be(ImportRejectionReason.GameFolder);

            File.Exists(file).Should().BeTrue();
        }

        [TestCase("drop/Release")]
        [TestCase("drop/Release/snes")]
        [TestCase("drop")]
        [TestCase("library")]
        public void should_never_ask_for_the_deletion_of_a_folder_of_the_library(string platformFolder)
        {
            var folder = platformFolder == "library" ? _game.Path : GivenFiles("Release", "sh2.nfo");

            Directory.CreateDirectory(folder);

            if (platformFolder != "library")
            {
                GivenPlatformFolders(Path.Combine(TempFolder, Path.Combine(platformFolder.Split('/'))));
            }

            Subject.ShouldDeleteFolder(new DirectoryInfo(folder)).Should().BeFalse();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_import_a_download_next_to_a_platform_folder()
        {
            GivenPlatformFolders(Path.Combine(TempFolder, "dro"));

            var folder = GivenFiles(Ps2Release, "sh2.iso", "sh2.nfo");

            Subject.ProcessPath(folder);

            _importedPaths.Should().Equal(Path.Combine(folder, "sh2.iso"));
            Directory.Exists(folder).Should().BeFalse();
        }

        [Test]
        public void should_import_the_single_file_of_a_console_release()
        {
            var folder = GivenFiles(Ps2Release, "sh2.iso", "sh2.nfo", Path.Combine("Sample", "sample.iso"));

            Subject.ProcessPath(folder);

            _importedPaths.Should().Equal(Path.Combine(folder, "sh2.iso"));
        }

        [Test]
        public void should_give_the_name_of_the_folder_to_the_decision_maker()
        {
            Subject.ProcessPath(GivenFiles(Ps2Release, "sh2.iso"));

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), _game, null, null, It.Is<ParsedContentInfo>(v => v.PlatformKey == "ps2"), true), Times.Once());
        }

        [Test]
        public void should_not_use_folder_if_file_import()
        {
            Subject.ProcessPath(Path.Combine(GivenFiles(Ps2Release, "sh2.iso"), "sh2.iso"));

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), _game, null, null, null, true), Times.Once());
        }

        [Test]
        public void should_not_process_if_file_and_folder_do_not_exist()
        {
            Subject.ProcessPath(Path.Combine(_dropFolder, "missing")).Should().BeEmpty();

            Mocker.GetMock<IParsingService>()
                .Verify(v => v.GetGameMatch(It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_delete_folder_if_only_accessories_remain()
        {
            var folder = GivenFiles(Ps2Release, "sh2.iso", "sh2.nfo", "sh2.sfv", "cover.jpg", Path.Combine("Sample", "sample.iso"));

            Subject.ProcessPath(folder);

            Directory.Exists(folder).Should().BeFalse();
            Directory.Exists(_dropFolder).Should().BeTrue();
            File.Exists(Path.Combine(_game.Path, "sh2.iso")).Should().BeTrue();
        }

        [TestCase("sh2.rar")]
        [TestCase("sh2.sbi")]
        [TestCase("other.bin")]
        public void should_not_delete_folder_if_another_file_remains(string file)
        {
            var folder = GivenFiles(Ps2Release, "sh2.iso", file);

            Subject.ProcessPath(folder);

            File.Exists(Path.Combine(folder, file)).Should().BeTrue();
            File.Exists(Path.Combine(_game.Path, "sh2.iso")).Should().BeTrue();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_delete_the_game_when_its_folder_was_moved_whole()
        {
            var folder = GivenFiles(PcRelease, "setup.exe", Path.Combine("data", "data.bin"));

            Subject.ProcessPath(folder);

            Directory.Exists(folder).Should().BeFalse();
            File.Exists(Path.Combine(_game.Path, PcRelease, "setup.exe")).Should().BeTrue();
            File.Exists(Path.Combine(_game.Path, PcRelease, "data", "data.bin")).Should().BeTrue();
        }

        [TestCase(Ps2Release, "sh2.iso")]
        [TestCase(PcRelease, "setup.exe", "data.bin")]
        public void should_not_delete_folder_if_the_import_failed(string release, params string[] files)
        {
            GivenImport(path => false);

            var folder = GivenFiles(release, files);

            Subject.ProcessPath(folder);

            Directory.GetFiles(folder).Select(Path.GetFileName).Should().BeEquivalentTo(files);
        }

        [TestCase(ImportMode.Auto, true, true)]
        [TestCase(ImportMode.Auto, false, false)]
        [TestCase(ImportMode.Move, false, true)]
        [TestCase(ImportMode.Copy, true, false)]
        public void should_only_delete_the_folder_of_a_download_that_was_moved(ImportMode importMode, bool canMoveFiles, bool deleted)
        {
            GivenDownloadOf("ps2");

            _trackedDownload.DownloadItem.CanMoveFiles = canMoveFiles;

            var folder = GivenFiles(Ps2Release, "sh2.iso", "sh2.nfo");

            ProcessDownload(folder, importMode);

            File.Exists(Path.Combine(folder, "sh2.nfo")).Should().Be(!deleted);
        }

        [TestCase("ps2", ImportRejectionReason.ArchiveFile, "game.rar", "game.r00")]
        [TestCase("pc", ImportRejectionReason.ArchiveFile, "game.zip")]
        [TestCase("ps2", ImportRejectionReason.NoGameFile, "readme.nfo")]
        [TestCase("ps2", ImportRejectionReason.ExecutableFile, "game.iso", "setup.exe")]
        [TestCase("ps2", ImportRejectionReason.DangerousFile, "game.iso", "game.lnk")]
        [TestCase("pc", ImportRejectionReason.ExecutableFile, "game.exe", "data.bin", "install.bat")]
        public void should_reject_a_folder_by_its_platform_and_files(string platformKey, ImportRejectionReason reason, params string[] files)
        {
            GivenDownloadOf(platformKey);

            var folder = GivenFiles(PcRelease, files);

            ReasonOf(ProcessDownload(folder)).Should().Be(reason);

            _importedPaths.Should().BeEmpty();
            Directory.GetFiles(folder).Should().HaveCount(files.Length);
        }

        [Test]
        public void should_not_reject_a_pc_game_for_its_program()
        {
            GivenDownloadOf("pc");

            ProcessDownload(GivenFiles(PcRelease, "setup.exe", "data.bin")).Single().Result.Should().Be(ImportResultType.Imported);
        }

        [TestCase("pc", ".bat", ImportRejectionReason.ExecutableFile)]
        [TestCase("pc", ".lnk", ImportRejectionReason.DangerousFile)]
        [TestCase("ps2", ".exe", ImportRejectionReason.ExecutableFile)]
        [TestCase("ps2", ".sfc", ImportRejectionReason.UnsupportedExtension)]
        public void should_reject_a_single_file_by_its_platform_and_extension(string platformKey, string extension, ImportRejectionReason reason)
        {
            GivenDownloadOf(platformKey);

            var file = Path.Combine(GivenFiles("", PcRelease + extension), PcRelease + extension);

            ReasonOf(ProcessDownload(file)).Should().Be(reason);
            File.Exists(file).Should().BeTrue();
        }
    }
}
