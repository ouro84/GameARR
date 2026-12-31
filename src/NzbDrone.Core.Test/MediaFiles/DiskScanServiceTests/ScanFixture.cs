using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.DiskScanServiceTests
{
    // What a scan links and detaches in folders that two Games and unknown files share. It never changes them.
    [TestFixture]
    public class ScanFixture : LibraryTest<DiskScanService>
    {
        [SetUp]
        public void Setup()
        {
            UseRealImport();

            Mocker.SetConstant<IMediaFileTableCleanupService>(Mocker.Resolve<MediaFileTableCleanupService>());
            Mocker.SetConstant<IAbandonedElementService>(Mocker.Resolve<AbandonedElementService>());
        }

        private void Scan(params Game[] games)
        {
            var files = LibraryFiles;

            Subject.Scan(games.ToList());

            LibraryFiles.Should().BeEquivalentTo(files);
        }

        private void VerifySkipped(Game game, Times times)
        {
            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<GameScanSkippedEvent>(e => e.Game == game && e.Reason == GameScanSkippedReason.PlatformFolderUnusable)), times);
        }

        [TestCase("Hades (2020).iso", "Hades (2020).iso")]
        [TestCase("Hades (2020)/hades.iso", "Hades (2020)")]
        [TestCase("Hades.2020-GROUP.iso", "Hades.2020-GROUP.iso")]
        [TestCase("Hades (2020).m3u/hades.iso", "Hades (2020).m3u")]
        public void should_link_an_element_that_has_the_title_and_the_year_of_a_game(string path, string name)
        {
            GivenFiles("ps2/" + path);

            Scan(Hades, Celeste);

            GetLinkedName(Hades, Ps2Id).Should().Be(name);
            Files.Should().ContainSingle().Which.IsFolder.Should().Be(path.Contains('/'));
        }

        [Test]
        public void should_write_no_playlist()
        {
            GivenFiles("ps2/Hades (2020)/hades (Disc 1).iso", "ps2/Hades (2020)/hades (Disc 2).iso");

            var files = LibraryFiles;

            Scan(Hades);

            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020)");
            LibraryFiles.Should().BeEquivalentTo(files);
        }

        [Test]
        public void should_link_each_element_to_its_own_game()
        {
            GivenFiles("ps2/Hades (2020).iso", "ps2/Celeste (2018).iso", "ps2/Tunic (2022).iso", "pc/Hades (2020)/hades.exe", "pc/Hades (2020)/data/level.bin");

            Scan(Hades, Celeste);

            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            GetLinkedName(Hades, PcId).Should().Be("Hades (2020)");
            Files.Should().HaveCount(3);
        }

        // Without the year, a wrong one, a DLC, another platform, several games or something else than a game
        [TestCase("ps2/Hades.iso")]
        [TestCase("ps2/Hades/hades.iso")]
        [TestCase("ps2/Hades (2019).iso")]
        [TestCase("ps2/Hades II (2020).iso")]
        [TestCase("ps2/[SNES] Hades (2020).iso")]
        [TestCase("ps2/Celeste (2018).iso")]
        [TestCase("ps2/Unknown/Hades (2020).iso")]
        [TestCase("ps2/Hades (2020).txt")]
        [TestCase("ps2/Hades (2020).rar")]
        [TestCase("ps2/Hades (2020)/readme.txt")]
        [TestCase("ps2/._Hades (2020).iso")]
        [TestCase("ps2/.hidden/Hades (2020).iso")]
        [TestCase("ps2/@eaDir/Hades (2020).iso")]
        [TestCase("ps2/.importing-0123456789abcdef/Hades (2020)/hades.iso")]
        public void should_not_link_what_does_not_designate_the_game(string path)
        {
            GivenFiles(path);

            Scan(Hades);

            Files.Should().BeEmpty();
            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_not_link_a_game_from_the_year_of_another_one()
        {
            GivenFiles("ps2/Hades (2018).iso", "ps2/Celeste (2020).iso");

            Scan(Hades, Celeste);

            Files.Should().BeEmpty();
        }

        [Test]
        public void should_link_nothing_when_two_games_have_the_same_title_and_year()
        {
            var sameGame = GivenGame("Hades", 2020, Ps2Id);

            GivenFiles("ps2/Hades (2020).iso");

            Scan(Hades, sameGame);

            Files.Should().BeEmpty();
        }

        // The other game is not part of this scan, and still counts
        [Test]
        public void should_link_nothing_when_a_game_that_is_not_scanned_has_the_same_title_and_year()
        {
            GivenGame("Hades", 2020, Ps2Id);
            GivenFiles("ps2/Hades (2020).iso");

            Scan(Hades);

            Files.Should().BeEmpty();
        }

        [Test]
        public void should_link_nothing_when_two_elements_designate_the_same_game()
        {
            GivenFiles("ps2/Hades (2020).iso", "ps2/Hades (2020).chd");

            Scan(Hades);

            Files.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_link_a_second_element_to_a_game_that_has_one()
        {
            GivenFiles("ps2/hades-release.iso", "ps2/Hades (2020).iso");
            GivenLinked(Hades, "ps2/hades-release.iso");

            Scan(Hades, Celeste);

            Files.Should().ContainSingle();
            GetLinkedName(Hades, Ps2Id).Should().Be("hades-release.iso");
        }

        // Its name is the one of Hades, the user has linked it to Celeste
        [Test]
        public void should_never_take_the_element_of_another_game([Values] bool isFolder)
        {
            GivenFiles(isFolder ? "ps2/Hades (2020)/hades.iso" : "ps2/Hades (2020).iso");

            var file = GivenLinked(Celeste, isFolder ? "ps2/Hades (2020)" : "ps2/Hades (2020).iso", isFolder);

            Scan(Hades, Celeste);
            Scan(Hades);

            Files.Should().ContainSingle(f => f.Id == file.Id && f.GameId == Celeste.Id);
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
        }

        [Test]
        public void should_only_detach_the_element_that_is_missing()
        {
            GivenFiles("ps2/Celeste (2018).iso", "pc/Hades (2020)/hades.exe", "pc/Hades (2020)/hades.bin");
            GivenLinked(Hades, "ps2/hades-release.iso");
            GivenLinked(Hades, "pc/Hades (2020)", true);
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            Scan(Hades, Celeste);

            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            GetLinkedName(Hades, PcId).Should().Be("Hades (2020)");
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
        }

        [Test]
        public void should_detach_nothing_when_the_disk_is_not_plugged_in([Values] bool isMissing)
        {
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            if (isMissing)
            {
                Directory.Delete(GetPath("ps2"));
            }

            Scan(Hades, Celeste);

            Files.Should().HaveCount(2);
            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            Directory.Exists(GetPath("ps2")).Should().Be(!isMissing);
            ExceptionVerification.ExpectedWarns(1);
        }

        // The folder is there when the scan starts
        [Test]
        public void should_detach_nothing_when_the_disk_is_unplugged_during_the_scan([Values] bool isMissing)
        {
            GivenFiles("ps2/Hades (2020).iso", "ps2/Celeste (2018).iso");
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            Mocker.GetMock<IAbandonedElementService>()
                  .Setup(s => s.Recover(It.Is<PlatformFolder>(f => f.PlatformId == Ps2Id)))
                  .Callback(() =>
                  {
                      Directory.Delete(GetPath("ps2"), true);

                      if (!isMissing)
                      {
                          Directory.CreateDirectory(GetPath("ps2"));
                      }
                  });
            Mocker.SetConstant(Mocker.GetMock<IAbandonedElementService>().Object);

            Subject.Scan([Hades, Celeste]);

            Files.Should().HaveCount(2);
            Directory.Exists(GetPath("ps2")).Should().Be(!isMissing);
            ExceptionVerification.IgnoreErrors();
            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_scan_the_platforms_whose_disk_is_plugged_in()
        {
            Directory.Delete(GetPath("ps2"));
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/hades.bin");

            Scan(Hades);

            GetLinkedName(Hades, PcId).Should().Be("Hades (2020)");
            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
            VerifySkipped(Hades, Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_tell_that_a_game_was_not_scanned()
        {
            GivenNoPlatformFolder(PcId);
            Directory.Delete(GetPath("ps2"));

            Scan(Hades);

            VerifySkipped(Hades, Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<GameScannedEvent>()), Times.Never());
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_publish_the_end_of_the_scan_of_each_game()
        {
            Scan(Hades, Celeste);

            foreach (var game in new[] { Hades, Celeste })
            {
                Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.Is<GameScannedEvent>(e => e.Game == game)), Times.Once());
            }
        }

        [Test]
        public void should_read_a_folder_once_whatever_the_number_of_games()
        {
            GivenFiles("ps2/Hades (2020).iso", "ps2/Celeste (2018).iso");

            var elements = new Mock<ILibraryElementService>();

            elements.Setup(s => s.FindUnlinked(It.IsAny<PlatformFolder>())).Returns([]);
            Mocker.SetConstant(elements.Object);

            Scan(Hades, Celeste);

            elements.Verify(v => v.FindUnlinked(It.Is<PlatformFolder>(f => f.PlatformId == Ps2Id)), Times.Once());
        }

        [Test]
        public void should_scan_every_game_with_the_command()
        {
            GivenFiles("ps2/Hades (2020).iso", "ps2/Celeste (2018).iso");

            Subject.Execute(new RescanGameCommand());

            Files.Should().HaveCount(2);
        }

        [Test]
        public void should_update_the_size_of_a_folder_from_all_its_files()
        {
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/data/one.bin");
            GivenLinked(Hades, "pc/Hades (2020)", true);

            Scan(Hades);

            Files.Single().Size.Should().Be("hades.exe".Length + "one.bin".Length);
        }

        [Test]
        public void should_leave_every_empty_folder()
        {
            GivenFiles("pc/Hades (2020)/hades.exe");
            GivenLinked(Hades, "pc/Hades (2020)", true);

            var emptyFolders = new[] { "pc/Hades (2020)/saves", "pc/empty", "ps2" };

            emptyFolders.ToList().ForEach(path => Directory.CreateDirectory(GetPath(path)));

            Scan(Hades, Celeste);

            emptyFolders.ToList().ForEach(VerifyFolderExists);
        }

        // Celeste was being replaced when the application stopped: the scan of Hades reads the same folder
        [Test]
        public void should_put_back_the_game_of_an_interrupted_replacement_before_anything_is_detached([Values] bool isScanned)
        {
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");
            GivenFiles($"ps2/{DiskElementTransferService.ReplacedPrefix}0123456789abcdef/Celeste (2018).iso", "ps2/Tunic (2022).iso");

            Subject.Scan(isScanned ? [Hades, Celeste] : [Hades]);

            LibraryFiles.Should().BeEquivalentTo("ps2/Celeste (2018).iso", "ps2/Tunic (2022).iso");
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_scan_the_other_folders_when_one_cannot_be_read()
        {
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/hades.bin");

            var realElements = Mocker.Resolve<ILibraryElementService>();
            var elements = new Mock<ILibraryElementService>();

            elements.Setup(s => s.FindUnlinked(It.IsAny<PlatformFolder>()))
                    .Returns<PlatformFolder>(folder => folder.PlatformId == Ps2Id ? throw new IOException("The disk does not answer") : realElements.FindUnlinked(folder));
            Mocker.SetConstant(elements.Object);

            Scan(Hades);

            GetLinkedName(Hades, PcId).Should().Be("Hades (2020)");
            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
