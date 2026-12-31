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
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    // What remains on disk after a replacement, step by step, on real files
    [TestFixture]
    public class GameReplacementFixture : CoreTest
    {
        public enum Import
        {
            Move,
            MoveAcrossDisks,
            Copy,
            HardLink
        }

        public enum Bin
        {
            None,
            SameDisk,
            OtherDisk
        }

        private static readonly string[] ChangingCalls =
        [
            "CreateFolder", "EnsureFolder", "MoveFile", "MoveFolder", "TransferFile", "DeleteFile", "DeleteFolder", "FolderSetLastWriteTime"
        ];

        private static readonly TestCaseData[] Cases =
        [
            new(false, false, Import.Move, Bin.SameDisk, true),
            new(false, false, Import.Move, Bin.None, true),
            new(false, false, Import.MoveAcrossDisks, Bin.OtherDisk, false),
            new(true, true, Import.Move, Bin.SameDisk, false),
            new(true, true, Import.Move, Bin.None, true),
            new(true, true, Import.MoveAcrossDisks, Bin.OtherDisk, true),
            new(true, true, Import.Copy, Bin.None, false),
            new(true, true, Import.HardLink, Bin.SameDisk, true),
            new(false, true, Import.Move, Bin.SameDisk, false),
            new(false, true, Import.HardLink, Bin.None, false),
            new(true, false, Import.Move, Bin.None, false),
            new(true, false, Import.Copy, Bin.OtherDisk, false)
        ];

        private IDiskProvider _realDisk;
        private string _root;
        private string _library;
        private string _bin;
        private string _source;
        private string _destination;
        private Game _game;
        private ContentFile _oldFile;
        private LocalContent _localContent;
        private Import _import;
        private Bin _binType;
        private bool _isDeletedFromDatabase;
        private int _runs;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _realDisk = Mocker.Resolve<IDiskProvider>();
            _runs = 0;
        }

        private void Arrange(bool oldIsFolder, bool newIsFolder, Import import, Bin bin, bool sameName)
        {
            _root = Path.Combine(TempFolder, $"run{++_runs}");
            _library = Path.Combine(_root, "library");
            _bin = Path.Combine(_root, "bin");
            _game = new Game { Id = 1, Title = "Hades", Path = Path.Combine(_library, "Hades") };
            _import = import;
            _binType = bin;
            _isDeletedFromDatabase = false;

            var oldName = (sameName ? "Hades" : "Hades old") + (oldIsFolder ? "" : ".iso");
            var newName = "Hades" + (newIsFolder ? "" : ".iso");

            _source = Path.Combine(_root, "downloads", newIsFolder ? "Hades-TENOKE" : "hades-tenoke.iso");
            _destination = Path.Combine(_game.Path, "PC", newName);
            _oldFile = new ContentFile { Id = 9, GameId = 1, IsFolder = oldIsFolder, RelativePath = Path.Combine("PC", oldName) };

            Directory.CreateDirectory(_bin);
            WriteGame(Path.Combine(_game.Path, _oldFile.RelativePath), oldIsFolder, "old");
            WriteGame(_source, newIsFolder, "new");

            _localContent = new LocalContent
            {
                Game = _game,
                Path = _source,
                IsFolder = newIsFolder,
                Contents = [new Content { Id = 3, PlatformId = 5, ContentFileId = 9, ContentFile = _oldFile }]
            };

            Mocker.GetMock<IConfigService>().Setup(s => s.RecycleBin).Returns(bin == Bin.None ? "" : _bin);
            Mocker.GetMock<IConfigService>().Setup(s => s.CopyUsingHardlinks).Returns(import == Import.HardLink);
            Mocker.GetMock<IGameService>().Setup(s => s.GetAllGamePaths()).Returns(new Dictionary<int, string> { { 1, _game.Path } });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGameIds(It.IsAny<List<int>>())).Returns(() => [_oldFile]);
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = _library }]);
            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(_library);
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.BuildPortPath(It.IsAny<Game>(), 5)).Returns(Path.Combine(_game.Path, "PC"));
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<Content>(), It.IsAny<Game>(), It.IsAny<ContentFile>(), It.IsAny<string>(), null, It.IsAny<List<CustomFormat>>()))
                  .Returns(_destination);
            Mocker.GetMock<IImportScript>()
                  .Setup(s => s.TryImport(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LocalContent>(), It.IsAny<ContentFile>(), It.IsAny<TransferMode>()))
                  .Returns(ScriptImportDecision.DeferMove);
        }

        private static void WriteGame(string path, bool isFolder, string text)
        {
            if (!isFolder)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, text);
                return;
            }

            Directory.CreateDirectory(Path.Combine(path, "data"));
            Directory.CreateDirectory(Path.Combine(path, "saves"));
            File.WriteAllText(Path.Combine(path, "game.exe"), text);
            File.WriteAllText(Path.Combine(path, "data", "level.bin"), text + " level");
        }

        private static bool IsComplete(string path, bool isFolder, string text)
        {
            if (!isFolder)
            {
                return File.Exists(path) && File.ReadAllText(path) == text;
            }

            return IsComplete(Path.Combine(path, "game.exe"), false, text) &&
                   IsComplete(Path.Combine(path, "data", "level.bin"), false, text + " level") &&
                   Directory.Exists(Path.Combine(path, "saves"));
        }

        private bool IsCompleteSomewhere(string folder, bool isFolder, string text)
        {
            return Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories).Any(path => IsComplete(path, isFolder, text));
        }

        private bool OldIsInPlace => IsComplete(Path.Combine(_game.Path, _oldFile.RelativePath), _oldFile.IsFolder, "old");
        private bool NewIsInPlace => IsComplete(_destination, _localContent.IsFolder, "new");
        private bool SourceIsIntact => IsComplete(_source, _localContent.IsFolder, "new");

        private string[] TemporaryFolders => Directory.GetDirectories(_root, "*", SearchOption.AllDirectories)
                                                      .Where(path => DiskElementTransferService.IsTemporaryFolder(Path.GetFileName(path)))
                                                      .ToArray();

        private string GetDisk(string path)
        {
            if (_import == Import.MoveAcrossDisks && path.StartsWith(Path.Combine(_root, "downloads")))
            {
                return "downloads";
            }

            return _binType == Bin.OtherDisk && path.StartsWith(_bin) ? "bin" : "library";
        }

        private object CallDisk(string method, object[] arguments, Func<object> call)
        {
            if (method == "GetMount")
            {
                return Mock.Of<IMount>(m => m.RootDirectory == GetDisk((string)arguments[0]));
            }

            if (method is "MoveFile" or "MoveFolder" && GetDisk((string)arguments[0]) != GetDisk((string)arguments[1]))
            {
                // The system copies a file under its final name, which this service must never ask for
                throw method == "MoveFolder" ? new IOException("Another disk") : new InvalidOperationException("Moved to another disk");
            }

            return call();
        }

        // Fails as late as possible: a part of the work is already done
        private static void Fail(string method, object[] arguments)
        {
            if (method == "TransferFile")
            {
                File.WriteAllText((string)arguments[1], "par");
            }

            if (method == "DeleteFolder" && (bool)arguments[1])
            {
                var file = Directory.GetFiles((string)arguments[0], "*", SearchOption.AllDirectories).FirstOrDefault();

                if (file != null)
                {
                    File.Delete(file);
                }
            }

            throw new IOException("Failure of " + method);
        }

        private bool TryUpgrade(Func<int, bool> fails, out int calls)
        {
            var count = 0;

            object Change(string method, object[] arguments, Func<object> call)
            {
                if (ChangingCalls.Contains(method) && fails(++count))
                {
                    Fail(method, arguments);
                }

                return CallDisk(method, arguments, call);
            }

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Delete(_oldFile, DeleteMediaFileReason.Upgrade))
                  .Callback(() =>
                  {
                      if (fails(++count))
                      {
                          throw new InvalidOperationException("Failure of the database");
                      }

                      _isDeletedFromDatabase = true;
                  });

            var disk = DiskProbe<IDiskProvider>.Create(_realDisk, Change);
            var fileTransfer = DiskProbe<IDiskTransferService>.Create(new DiskTransferService(DiskProbe<IDiskProvider>.Create(_realDisk, CallDisk), TestLogger), Change);

            try
            {
                GetUpgradeService(disk, fileTransfer).UpgradeContentFile(_localContent.ToContentFile(), _localContent, _import is Import.Copy or Import.HardLink);

                return true;
            }
            catch (Exception ex) when (ex.Message.StartsWith("Failure of") || ex.InnerException?.Message.StartsWith("Failure of") == true)
            {
                return false;
            }
            finally
            {
                calls = count;
            }
        }

        private UpgradeMediaFileService GetUpgradeService(IDiskProvider disk, IDiskTransferService fileTransfer = null)
        {
            var config = Mocker.Resolve<IConfigService>();
            var transfer = new DiskElementTransferService(disk, fileTransfer ?? new DiskTransferService(disk, TestLogger), TestLogger);
            var mover = new ContentFileMovingService(Mocker.Resolve<IContentService>(),
                Mocker.Resolve<IUpdateContentFileService>(),
                Mocker.Resolve<IBuildFileNames>(),
                transfer,
                disk,
                Mocker.Resolve<IMediaFileAttributeService>(),
                Mocker.Resolve<IImportScript>(),
                Mocker.Resolve<IRootFolderService>(),
                Mocker.Resolve<IEventAggregator>(),
                config,
                Mocker.Resolve<IPlatformPathService>(),
                TestLogger);

            return new UpgradeMediaFileService(new RecycleBinProvider(transfer, disk, config, Mocker.Resolve<IPlatformFolderService>(), TestLogger),
                Mocker.Resolve<IMediaFileService>(),
                mover,
                disk,
                GetElementService(disk),
                Mocker.Resolve<IPlatformPathService>(),
                TestLogger);
        }

        private DiskElementService GetElementService(IDiskProvider disk)
        {
            return new DiskElementService(disk,
                Mocker.Resolve<IGameService>(),
                Mocker.Resolve<IRootFolderService>(),
                Mocker.Resolve<IPlatformFolderService>(),
                Mocker.Resolve<IPlatformPathService>(),
                Mocker.Resolve<IMediaFileService>(),
                Mocker.Resolve<IConfigService>());
        }

        // Of a replacement that succeeds: one that fails stops earlier
        private int CountSteps(bool oldIsFolder, bool newIsFolder, Import import, Bin bin, bool sameName)
        {
            Arrange(oldIsFolder, newIsFolder, import, bin, sameName);
            TryUpgrade(_ => false, out var steps).Should().BeTrue();

            return steps;
        }

        private void VerifyReplaced(string context)
        {
            NewIsInPlace.Should().BeTrue(context);
            _isDeletedFromDatabase.Should().BeTrue(context);

            if (_binType != Bin.None)
            {
                IsCompleteSomewhere(_bin, _oldFile.IsFolder, "old").Should().BeTrue(context);
            }

            if (_import is Import.Copy or Import.HardLink)
            {
                SourceIsIntact.Should().BeTrue(context);
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void should_replace_a_game(bool oldIsFolder, bool newIsFolder, Import import, Bin bin, bool sameName)
        {
            Arrange(oldIsFolder, newIsFolder, import, bin, sameName);

            TryUpgrade(_ => false, out var calls).Should().BeTrue();

            VerifyReplaced("nothing failed");
            TemporaryFolders.Should().BeEmpty();
            Directory.GetFileSystemEntries(Path.Combine(_game.Path, "PC")).Should().Equal(_destination);
            IsCompleteSomewhere(_root, oldIsFolder, "old").Should().Be(bin != Bin.None);
            (File.Exists(_source) || Directory.Exists(_source)).Should().Be(import is Import.Copy or Import.HardLink);
            calls.Should().BeGreaterThan(5);
        }

        [TestCaseSource(nameof(Cases))]
        public void should_keep_the_previous_game_when_any_step_fails(bool oldIsFolder, bool newIsFolder, Import import, Bin bin, bool sameName)
        {
            var steps = CountSteps(oldIsFolder, newIsFolder, import, bin, sameName);

            for (var step = 1; step <= steps; step++)
            {
                var failingStep = step;

                Arrange(oldIsFolder, newIsFolder, import, bin, sameName);

                var isReplaced = TryUpgrade(call => call == failingStep, out _);
                var context = $"step {failingStep} failed, replaced: {isReplaced}";

                if (isReplaced)
                {
                    VerifyReplaced(context);
                }
                else
                {
                    OldIsInPlace.Should().BeTrue(context);
                    SourceIsIntact.Should().BeTrue(context);
                    _isDeletedFromDatabase.Should().BeFalse(context);
                }
            }

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        [TestCaseSource(nameof(Cases))]
        public void should_lose_nothing_when_everything_stops_at_any_step(bool oldIsFolder, bool newIsFolder, Import import, Bin bin, bool sameName)
        {
            var steps = CountSteps(oldIsFolder, newIsFolder, import, bin, sameName);

            for (var step = 1; step <= steps; step++)
            {
                var lastStep = step;

                Arrange(oldIsFolder, newIsFolder, import, bin, sameName);

                TryUpgrade(call => call >= lastStep, out _);

                VerifyNothingLost($"everything stopped at step {lastStep}");

                GetElementService(_realDisk).GetCandidates(Path.Combine(_game.Path, "PC"))
                                            .Should().NotContain(path => DiskElementTransferService.IsTemporaryFolder(Path.GetFileName(path)));

                Recover();
                VerifyNothingLost($"everything stopped at step {lastStep}, then a scan");

                if (bin == Bin.None && !_isDeletedFromDatabase && !(sameName && NewIsInPlace))
                {
                    OldIsInPlace.Should().BeTrue($"everything stopped at step {lastStep}, then a scan");
                }
            }

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        private void VerifyNothingLost(string context)
        {
            IsCompleteSomewhere(_root, _localContent.IsFolder, "new").Should().BeTrue(context);

            if (_binType != Bin.None || !_isDeletedFromDatabase)
            {
                IsCompleteSomewhere(_root, _oldFile.IsFolder, "old").Should().BeTrue(context);
            }
        }

        // As the first scan after a restart
        private void Recover()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByGame(1))
                  .Returns(_isDeletedFromDatabase ? [] : [_oldFile]);

            var transfer = new DiskElementTransferService(_realDisk, new DiskTransferService(_realDisk, TestLogger), TestLogger);

            new AbandonedElementService(_realDisk, Mocker.Resolve<IMediaFileService>(), transfer, Mocker.Resolve<IPlatformPathService>(), TestLogger).Recover(_game);
        }

        [Test]
        public void should_tell_where_each_game_is_when_nothing_can_be_put_back()
        {
            Arrange(true, true, Import.Move, Bin.None, false);

            // Steps 1 to 5: folder of the new game, new game, folder of the old game, old game, final name
            TryUpgrade(call => call >= 5, out _).Should().BeFalse();

            var folders = TemporaryFolders.Select(Path.GetFileName).ToList();

            folders.Should().HaveCount(2);
            folders.Should().ContainSingle(name => name.StartsWith(DiskElementTransferService.ImportingPrefix));
            folders.Should().ContainSingle(name => name.StartsWith(DiskElementTransferService.ReplacedPrefix));

            ExceptionVerification.ExpectedErrors(2);
        }

        [Test]
        public void should_refuse_a_name_that_another_game_has()
        {
            Arrange(true, true, Import.Move, Bin.SameDisk, false);
            WriteGame(_destination, true, "another game");

            Assert.Throws<DestinationAlreadyExistsException>(() =>
                GetUpgradeService(_realDisk).UpgradeContentFile(_localContent.ToContentFile(), _localContent));

            IsComplete(_destination, true, "another game").Should().BeTrue();
            OldIsInPlace.Should().BeTrue();
            SourceIsIntact.Should().BeTrue();
            Directory.GetFileSystemEntries(_bin).Should().BeEmpty();
        }

        [TestCase(Bin.None)]
        [TestCase(Bin.SameDisk)]
        [TestCase(Bin.OtherDisk)]
        public void should_replace_a_folder_by_a_file_that_goes_inside_the_same_path(Bin bin)
        {
            Arrange(true, false, Import.Move, bin, true);
            _destination = Path.Combine(_game.Path, "PC", "Hades", "Hades.iso");
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<Content>(), It.IsAny<Game>(), It.IsAny<ContentFile>(), It.IsAny<string>(), null, It.IsAny<List<CustomFormat>>()))
                  .Returns(_destination);

            TryUpgrade(_ => false, out var _).Should().BeTrue();

            VerifyReplaced("nothing failed");
            Directory.GetFileSystemEntries(Path.GetDirectoryName(_destination)).Should().Equal(_destination);
        }

        [Test]
        public void should_never_replace_a_folder_that_holds_the_element_of_another_file()
        {
            Arrange(true, true, Import.Move, Bin.SameDisk, false);

            var otherFile = new ContentFile { Id = 10, GameId = 1, RelativePath = Path.Combine(_oldFile.RelativePath, "data", "level.bin") };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGameIds(It.IsAny<List<int>>())).Returns([_oldFile, otherFile]);

            Assert.Throws<InvalidOperationException>(() =>
                GetUpgradeService(_realDisk).UpgradeContentFile(_localContent.ToContentFile(), _localContent));

            OldIsInPlace.Should().BeTrue();
            SourceIsIntact.Should().BeTrue();
        }

        [TestCase("")]
        [TestCase(".")]
        [TestCase("..")]
        [TestCase("../..")]
        [TestCase("PC/../..")]
        [TestCase("../Another")]
        public void should_never_replace_the_game_folder_nor_what_is_outside_of_it(string relativePath)
        {
            Arrange(true, true, Import.Move, Bin.None, false);
            WriteGame(Path.Combine(_library, "Another"), true, "another game");
            _oldFile.RelativePath = relativePath;

            Assert.Throws<InvalidOperationException>(() =>
                GetUpgradeService(_realDisk).UpgradeContentFile(_localContent.ToContentFile(), _localContent));

            IsComplete(Path.Combine(_game.Path, "PC", "Hades old"), true, "old").Should().BeTrue();
            IsComplete(Path.Combine(_library, "Another"), true, "another game").Should().BeTrue();
            SourceIsIntact.Should().BeTrue();
            _isDeletedFromDatabase.Should().BeFalse();
        }

        [Test]
        public void should_never_replace_a_folder_that_holds_another_game()
        {
            Arrange(true, true, Import.Move, Bin.None, false);
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(new Dictionary<int, string> { { 1, _game.Path }, { 2, Path.Combine(_game.Path, "PC", "Hades old", "Another") } });

            Assert.Throws<InvalidOperationException>(() =>
                GetUpgradeService(_realDisk).UpgradeContentFile(_localContent.ToContentFile(), _localContent));

            OldIsInPlace.Should().BeTrue();
        }

        [TestCase(Bin.None)]
        [TestCase(Bin.SameDisk)]
        [TestCase(Bin.OtherDisk)]
        public void should_not_touch_a_game_that_is_running(Bin bin)
        {
            // Elsewhere, an open file can be moved and stays usable
            WindowsOnly();
            Arrange(true, true, Import.Move, bin, true);

            using (File.Open(Path.Combine(_game.Path, "PC", "Hades", "data", "level.bin"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.Catch<IOException>(() =>
                    GetUpgradeService(DiskProbe<IDiskProvider>.Create(_realDisk, CallDisk)).UpgradeContentFile(_localContent.ToContentFile(), _localContent));
            }

            OldIsInPlace.Should().BeTrue();
            SourceIsIntact.Should().BeTrue();
            _isDeletedFromDatabase.Should().BeFalse();
            TemporaryFolders.Should().BeEmpty();

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        // Read-only for its owner: Windows lets such a folder move, the other systems do not
        private static void SetReadOnly(string folder, bool isReadOnly)
        {
            foreach (var path in Directory.GetDirectories(folder, "*", SearchOption.AllDirectories).Append(folder))
            {
                if (OsInfo.IsWindows)
                {
                    File.SetAttributes(path, isReadOnly ? FileAttributes.ReadOnly | FileAttributes.Directory : FileAttributes.Directory);
                }
                else
                {
                    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserExecute | (isReadOnly ? UnixFileMode.None : UnixFileMode.UserWrite));
                }
            }
        }

        private void GiveBackWriteAccess()
        {
            foreach (var folder in Directory.GetDirectories(_root))
            {
                SetReadOnly(folder, false);
            }
        }

        [TestCase(true, Import.Move, Bin.None)]
        [TestCase(true, Import.Move, Bin.SameDisk)]
        [TestCase(true, Import.MoveAcrossDisks, Bin.OtherDisk)]
        [TestCase(false, Import.Move, Bin.SameDisk)]
        [TestCase(false, Import.MoveAcrossDisks, Bin.SameDisk)]
        [TestCase(false, Import.Copy, Bin.None)]
        public void should_lose_nothing_with_a_read_only_folder(bool oldIsReadOnly, Import import, Bin bin)
        {
            Arrange(true, true, import, bin, false);

            var readOnlyFolder = oldIsReadOnly ? Path.Combine(_game.Path, _oldFile.RelativePath) : _source;
            var isReplaced = false;

            SetReadOnly(readOnlyFolder, true);

            try
            {
                GetUpgradeService(DiskProbe<IDiskProvider>.Create(_realDisk, CallDisk)).UpgradeContentFile(_localContent.ToContentFile(), _localContent, import == Import.Copy);
                isReplaced = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                OsInfo.IsWindows.Should().BeFalse("the attribute of a folder does not prevent its replacement on Windows: " + ex);
            }
            finally
            {
                GiveBackWriteAccess();
            }

            if (isReplaced)
            {
                NewIsInPlace.Should().BeTrue();
                IsCompleteSomewhere(_bin, true, "old").Should().Be(bin != Bin.None);
            }
            else
            {
                OldIsInPlace.Should().BeTrue();
                SourceIsIntact.Should().BeTrue();
                _isDeletedFromDatabase.Should().BeFalse();
            }

            if (OsInfo.IsWindows)
            {
                TemporaryFolders.Should().BeEmpty();
            }
            else
            {
                ExceptionVerification.IgnoreWarns();
                ExceptionVerification.IgnoreErrors();
            }
        }

        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        [TestCase(false, true)]
        public void should_leave_a_seeding_torrent_as_it_is_after_the_game_is_replaced(bool isFolder, bool hasBin)
        {
            Arrange(isFolder, isFolder, Import.HardLink, hasBin ? Bin.SameDisk : Bin.None, true);

            var files = isFolder ? Directory.GetFiles(_source, "*", SearchOption.AllDirectories) : [_source];
            var date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            files.ToList().ForEach(file => File.SetLastWriteTimeUtc(file, date));

            var service = GetUpgradeService(_realDisk);

            service.UpgradeContentFile(_localContent.ToContentFile(), _localContent, true);
            NewIsInPlace.Should().BeTrue();

            // The imported game is replaced in turn
            var torrent = _source;
            _source = Path.Combine(_root, "downloads", "newer");
            WriteGame(_source, isFolder, "newer");
            _localContent.Path = _source;
            _oldFile = new ContentFile { Id = 10, GameId = 1, IsFolder = isFolder, RelativePath = _oldFile.RelativePath };
            _localContent.Contents.Single().ContentFile = _oldFile;
            service.UpgradeContentFile(_localContent.ToContentFile(), _localContent);

            IsComplete(_destination, isFolder, "newer").Should().BeTrue();
            IsComplete(torrent, isFolder, "new").Should().BeTrue();
            files.Select(File.GetLastWriteTimeUtc).Should().OnlyContain(d => d == date);

            if (hasBin)
            {
                IsCompleteSomewhere(_bin, isFolder, "new").Should().BeTrue();
            }
        }

        [TestCase(ScriptImportDecision.MoveComplete)]
        [TestCase(ScriptImportDecision.DeferMove)]
        public void should_tell_the_import_script_where_the_previous_game_went(ScriptImportDecision decision)
        {
            Arrange(true, true, Import.Move, Bin.SameDisk, true);

            Mocker.GetMock<IConfigService>().Setup(s => s.UseScriptImport).Returns(true);
            Mocker.GetMock<IImportScript>()
                  .Setup(s => s.TryImport(_source, _destination, _localContent, It.IsAny<ContentFile>(), It.IsAny<TransferMode>()))
                  .Returns(() =>
                  {
                      IsComplete(_localContent.OldFiles.Single().RecycleBinPath, true, "old").Should().BeTrue();

                      if (decision == ScriptImportDecision.MoveComplete)
                      {
                          Directory.Move(_source, _destination);
                      }

                      return decision;
                  });

            TryUpgrade(_ => false, out _).Should().BeTrue();

            VerifyReplaced("the script succeeded");
        }

        [TestCase(Bin.None)]
        [TestCase(Bin.SameDisk)]
        public void should_put_the_previous_game_back_when_the_import_script_fails(Bin bin)
        {
            Arrange(true, true, Import.Move, bin, true);

            Mocker.GetMock<IConfigService>().Setup(s => s.UseScriptImport).Returns(true);
            Mocker.GetMock<IImportScript>()
                  .Setup(s => s.TryImport(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LocalContent>(), It.IsAny<ContentFile>(), It.IsAny<TransferMode>()))
                  .Throws(new ScriptImportException("Failure of the script"));

            TryUpgrade(_ => false, out _).Should().BeFalse();

            OldIsInPlace.Should().BeTrue();
            SourceIsIntact.Should().BeTrue();
            _isDeletedFromDatabase.Should().BeFalse();
            TemporaryFolders.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
