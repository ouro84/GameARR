using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Crypto;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class DiskElementTransferServiceFixture : CoreTest<DiskElementTransferService>
    {
        private static readonly string[] Files = ["game.exe", Path.Combine("data", "level.bin"), Path.Combine("data", ".hidden")];

        private string _source;
        private string _library;
        private string _destination;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _source = Path.Combine(TempFolder, "downloads", "Hades-TENOKE");
            _library = Path.Combine(TempFolder, "library");
            _destination = Path.Combine(_library, "Hades");

            Directory.CreateDirectory(_library);
            Directory.CreateDirectory(Path.Combine(_source, "saves"));

            foreach (var file in Files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_source, file)));
                File.WriteAllText(Path.Combine(_source, file), file);
            }
        }

        // The copy of the second file fails, as on a full disk
        private void GivenFailingCopy()
        {
            var realService = Mocker.Resolve<IDiskTransferService>();
            var count = 0;
            var mock = new Mock<IDiskTransferService>();

            mock.Setup(s => s.TransferFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TransferMode>(), It.IsAny<bool>()))
                .Returns<string, string, TransferMode, bool>((source, target, mode, overwrite) =>
                {
                    if (++count == 2)
                    {
                        throw new IOException("Disk full");
                    }

                    return realService.TransferFile(source, target, mode, overwrite);
                });

            Mocker.SetConstant(mock.Object);
        }

        private static void VerifyComplete(string folder)
        {
            foreach (var file in Files)
            {
                File.ReadAllText(Path.Combine(folder, file)).Should().Be(file);
            }

            Directory.Exists(Path.Combine(folder, "saves")).Should().BeTrue();
        }

        private void VerifyNoOtherFolder(params string[] expected)
        {
            Directory.GetFileSystemEntries(_library).Select(Path.GetFileName).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_never_create_the_folder_that_receives_a_game([Values(TransferMode.Move, TransferMode.Copy)] TransferMode mode)
        {
            Directory.Delete(_library);

            Assert.Throws<DirectoryNotFoundException>(() => Subject.Transfer(_source, _destination, mode));

            Directory.Exists(_library).Should().BeFalse();
            VerifyComplete(_source);
        }

        [Test]
        public void should_move_the_whole_folder()
        {
            Subject.Transfer(_source, _destination, TransferMode.Move);

            VerifyComplete(_destination);
            VerifyNoOtherFolder("Hades");
            Directory.Exists(_source).Should().BeFalse();
        }

        [TestCase(TransferMode.Copy)]
        [TestCase(TransferMode.HardLink)]
        [TestCase(TransferMode.HardLinkOrCopy)]
        public void should_leave_the_source_of_a_seeding_torrent_as_it_is(TransferMode mode)
        {
            Subject.Transfer(_source, _destination, mode);

            VerifyComplete(_source);
            VerifyComplete(_destination);
            VerifyNoOtherFolder("Hades");
        }

        [TestCase(TransferMode.Move)]
        [TestCase(TransferMode.Copy)]
        [TestCase(TransferMode.HardLinkOrCopy)]
        public void should_never_write_in_a_folder_that_already_exists(TransferMode mode)
        {
            Directory.CreateDirectory(_destination);
            File.WriteAllText(Path.Combine(_destination, "game.exe"), "another game");

            Assert.Throws<DestinationAlreadyExistsException>(() => Subject.Transfer(_source, _destination, mode));

            VerifyComplete(_source);
            Directory.GetFileSystemEntries(_destination).Should().ContainSingle();
            File.ReadAllText(Path.Combine(_destination, "game.exe")).Should().Be("another game");
        }

        [TestCase(TransferMode.Move)]
        [TestCase(TransferMode.Copy)]
        public void should_refuse_a_destination_inside_the_source(TransferMode mode)
        {
            Assert.Throws<IOException>(() => Subject.Transfer(_source, Path.Combine(_source, "data", "Hades"), mode));

            VerifyComplete(_source);
        }

        [TestCase(TransferMode.Copy)]
        [TestCase(TransferMode.HardLinkOrCopy)]
        public void should_leave_nothing_behind_when_the_copy_fails(TransferMode mode)
        {
            GivenFailingCopy();

            Assert.Throws<IOException>(() => Subject.Transfer(_source, _destination, mode));

            VerifyComplete(_source);
            VerifyNoOtherFolder();
        }

        [Test]
        public void should_keep_the_source_when_a_move_between_two_disks_fails()
        {
            GivenFailingCopy();
            GivenAnotherDisk();

            Assert.Throws<IOException>(() => Subject.Transfer(_source, _destination, TransferMode.Move));

            VerifyComplete(_source);
            VerifyNoOtherFolder();
        }

        [Test]
        public void should_copy_then_delete_the_source_between_two_disks()
        {
            GivenAnotherDisk();

            Subject.Transfer(_source, _destination, TransferMode.Move);

            VerifyComplete(_destination);
            VerifyNoOtherFolder("Hades");
            Directory.Exists(_source).Should().BeFalse();
        }

        // Only the rename of the source fails: everything else goes to the real disk
        private void GivenAnotherDisk()
        {
            var probe = DiskProbe<IDiskProvider>.Create(Mocker.Resolve<IDiskProvider>(), (method, arguments, call) =>
                method == "MoveFolder" && (string)arguments[0] == _source ? throw new IOException("Another disk") : call());

            Mocker.SetConstant(probe);
        }

        // The file came after the folder was read. The copy may be the same file as the one that a torrent client is seeding.
        [Test]
        public void should_never_write_a_playlist_over_a_file_of_the_game([Values(TransferMode.Move, TransferMode.Copy, TransferMode.HardLink)] TransferMode mode, [Values] bool isRenamed)
        {
            File.WriteAllText(Path.Combine(_source, "Hades.m3u"), "release");
            File.WriteAllText(Path.Combine(_source, "old.m3u"), "old");

            var layout = isRenamed ? new ElementLayout(".m3u", "old.m3u") : new ElementLayout(".m3u", null, "new");

            Assert.Throws<DestinationAlreadyExistsException>(() => Subject.Transfer(_source, Path.Combine(_library, "Hades.m3u"), mode, null, layout));

            VerifyComplete(_source);
            File.ReadAllText(Path.Combine(_source, "Hades.m3u")).Should().Be("release");
            File.ReadAllText(Path.Combine(_source, "old.m3u")).Should().Be("old");
            VerifyNoOtherFolder();
            ExceptionVerification.IgnoreWarns();
        }

        // The previous game leaves its place once the new one only has to take it
        [Test]
        public void should_not_touch_the_previous_game_when_the_playlist_is_refused([Values(TransferMode.Move, TransferMode.Copy, TransferMode.HardLink)] TransferMode mode)
        {
            var replacement = new Mock<IElementReplacement>();

            replacement.SetupGet(s => s.Paths).Returns([_destination]);
            File.WriteAllText(Path.Combine(_source, "Hades.m3u"), "release");

            Assert.Throws<DestinationAlreadyExistsException>(() => Subject.Transfer(_source, Path.Combine(_library, "Hades.m3u"), mode, replacement.Object, new ElementLayout(".m3u", null, "new")));

            replacement.Verify(v => v.Remove(), Times.Never());
            VerifyComplete(_source);
            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_start_again_after_an_import_that_was_cut_short()
        {
            GivenFailingCopy();
            Assert.Throws<IOException>(() => Subject.Transfer(_source, _destination, TransferMode.Copy));

            var leftover = Path.Combine(_library, DiskElementTransferService.CopyingPrefix + HashConverter.GetHash(_source + "|Hades").ToHexString()[..16]);
            Directory.CreateDirectory(leftover);
            File.WriteAllText(Path.Combine(leftover, "partial.bin"), "partial");

            Subject.Transfer(_source, _destination, TransferMode.Copy);

            VerifyComplete(_destination);
            File.Exists(Path.Combine(_destination, "partial.bin")).Should().BeFalse();
            VerifyNoOtherFolder("Hades");

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_move_a_folder_with_read_only_files()
        {
            File.SetAttributes(Path.Combine(_source, "game.exe"), FileAttributes.ReadOnly);

            Subject.Transfer(_source, _destination, TransferMode.Move);

            VerifyComplete(_destination);
            Directory.Exists(_source).Should().BeFalse();
        }
    }
}
