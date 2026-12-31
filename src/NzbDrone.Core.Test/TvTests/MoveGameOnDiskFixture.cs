using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    // What remains on disk after a Game that holds folder games is moved, on real files
    [TestFixture]
    public class MoveGameOnDiskFixture : CoreTest<MoveGameService>
    {
        private static readonly string[] Files = ["PC/Hades/hades.exe", "PC/Hades/debug.log", "PC/Hades/data/level.bin", "PS2/Hades.iso"];

        private Game _game;
        private string _source;
        private string _destination;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _source = Path.Combine(TempFolder, "first", "Hades");
            _destination = Path.Combine(TempFolder, "second", "Hades");
            _game = new Game { Id = 1, Title = "Hades", Path = _destination };

            foreach (var file in Files)
            {
                Write(Path.Combine(_source, file), file);
            }

            Directory.CreateDirectory(Path.Combine(_source, "PC", "Hades", "saves"));
            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(1)).Returns(_game);
        }

        private static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        private void GivenAnotherDisk(int failingCopy = 0)
        {
            var copies = 0;

            var probe = DiskProbe<IDiskProvider>.Create(Mocker.Resolve<IDiskProvider>(), (method, arguments, call) =>
            {
                if (method == "MoveFolder" && (string)arguments[0] == _source)
                {
                    throw new IOException("Another disk");
                }

                if (method == "GetMount")
                {
                    return Mock.Of<IMount>(m => m.RootDirectory == (((string)arguments[0]).StartsWith(_source) ? "first" : "second"));
                }

                if (method == "CopyFile" && ++copies == failingCopy)
                {
                    throw new IOException("Disk full");
                }

                return call();
            });

            Mocker.SetConstant(probe);
            Mocker.SetConstant<IDiskTransferService>(new DiskTransferService(probe, TestLogger));
        }

        private void Move()
        {
            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());

            Subject.Execute(new MoveGameCommand { GameId = 1, SourcePath = _source, DestinationPath = _destination });
        }

        private static void VerifyComplete(string folder)
        {
            Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                     .Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/'))
                     .Should().BeEquivalentTo(Files);

            Files.Should().OnlyContain(file => File.ReadAllText(Path.Combine(folder, file)) == file);
            Directory.Exists(Path.Combine(folder, "PC", "Hades", "saves")).Should().BeTrue();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_move_everything(bool isAnotherDisk)
        {
            if (isAnotherDisk)
            {
                GivenAnotherDisk();
            }

            Move();

            VerifyComplete(_destination);
            Directory.Exists(_source).Should().BeFalse();
            Directory.GetFileSystemEntries(Path.GetDirectoryName(_destination)).Should().ContainSingle();
            _game.Path.Should().Be(_destination);
        }

        [Test]
        public void should_leave_the_game_where_it_is_when_the_copy_fails()
        {
            GivenAnotherDisk(3);

            Move();

            VerifyComplete(_source);
            Directory.GetFileSystemEntries(Path.GetDirectoryName(_destination)).Should().BeEmpty();
            _game.Path.Should().Be(_source);
            ExceptionVerification.ExpectedErrors(1);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_not_write_over_a_folder_that_already_holds_files(bool isAnotherDisk)
        {
            if (isAnotherDisk)
            {
                GivenAnotherDisk();
            }

            var file = Path.Combine(_destination, "PC", "Hades", "hades.exe");

            Write(file, "another game");
            Move();

            VerifyComplete(_source);
            File.ReadAllText(file).Should().Be("another game");
            Directory.GetFiles(_destination, "*", SearchOption.AllDirectories).Should().ContainSingle();
            _game.Path.Should().Be(_source);
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_move_to_an_empty_folder()
        {
            Directory.CreateDirectory(_destination);

            Move();

            VerifyComplete(_destination);
            Directory.Exists(_source).Should().BeFalse();
        }
    }
}
