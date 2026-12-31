using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    // What a scan does with the temporary folders of an interrupted import, on real files
    [TestFixture]
    public class AbandonedElementServiceFixture : CoreTest<AbandonedElementService>
    {
        private const string Id = "0123456789abcdef";

        private PlatformFolder _folder;
        private List<ContentFile> _files;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _folder = new PlatformFolder { PlatformId = 1, Path = Path.Combine(TempFolder, "pc") };
            _files = [new ContentFile { GameId = 1, IsFolder = true, RelativePath = "Hades" }, new ContentFile { GameId = 2, IsFolder = true, RelativePath = "Celeste" }];

            Directory.CreateDirectory(_folder.Path);

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByPlatform(1)).Returns(() => _files);
            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
        }

        private string GivenGame(string prefix)
        {
            var folder = Path.Combine(_folder.Path, prefix + Id, "Hades");

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "hades.exe"), prefix);

            return Path.Combine(folder, "hades.exe");
        }

        private string[] GetFiles()
        {
            return Directory.GetFiles(_folder.Path, "*", SearchOption.AllDirectories).ToArray();
        }

        [TestCase(DiskElementTransferService.CopyingPrefix)]
        [TestCase(DiskElementTransferService.ImportingPrefix)]
        [TestCase(DiskElementTransferService.ReplacedPrefix)]
        public void should_tell_where_a_game_is_and_leave_it(string prefix)
        {
            _files.Clear();

            var file = GivenGame(prefix);

            Subject.Recover(_folder);

            GetFiles().Should().Equal(file);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_put_back_a_game_that_is_still_linked()
        {
            GivenGame(DiskElementTransferService.ReplacedPrefix);

            Subject.Recover(_folder);

            GetFiles().Should().Equal(Path.Combine(_folder.Path, "Hades", "hades.exe"));
            Directory.GetDirectories(_folder.Path).Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_put_back_a_game_over_the_new_one()
        {
            var previousGame = GivenGame(DiskElementTransferService.ReplacedPrefix);
            var newGame = Path.Combine(_folder.Path, "Hades", "hades.exe");

            Directory.CreateDirectory(Path.GetDirectoryName(newGame));
            File.WriteAllText(newGame, "new");

            Subject.Recover(_folder);

            GetFiles().Should().BeEquivalentTo(previousGame, newGame);
            File.ReadAllText(newGame).Should().Be("new");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_finish_a_deletion()
        {
            GivenGame(DiskElementTransferService.DeletingPrefix);

            Subject.Recover(_folder);

            Directory.GetFileSystemEntries(_folder.Path).Should().BeEmpty();
        }

        [Test]
        public void should_not_touch_the_game_of_an_import_that_is_running()
        {
            var path = Path.Combine(_folder.Path, "Hades");

            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "hades.exe"), "game");

            var asidePath = Mocker.Resolve<IDiskElementTransferService>().SetAside(path);

            Subject.Recover(_folder);

            GetFiles().Should().Equal(Path.Combine(asidePath, "hades.exe"));
        }

        [Test]
        public void should_leave_the_folders_of_a_linked_game()
        {
            var folder = Path.Combine(_folder.Path, "Hades", DiskElementTransferService.DeletingPrefix + Id);

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "file.bin"), "of the game");

            Subject.Recover(_folder);

            GetFiles().Should().Equal(Path.Combine(folder, "file.bin"));
        }
    }
}
