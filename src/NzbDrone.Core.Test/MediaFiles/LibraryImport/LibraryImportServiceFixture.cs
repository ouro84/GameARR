using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.LibraryImport;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.LibraryImport
{
    // From the choices of the user to the links, with a real database and real files. The disk never changes.
    [TestFixture]
    public class LibraryImportServiceFixture : LibraryTest<LibraryImportService>
    {
        private const int TunicId = 100;
        private const int OkamiId = 101;

        private List<bool> _monitoredAtLink;

        [SetUp]
        public void Setup()
        {
            _monitoredAtLink = [];

            UseRealImport();

            Mocker.GetMock<IAutoTaggingService>().Setup(s => s.GetTagChanges(It.IsAny<Game>())).Returns(new AutoTaggingChanges());

            Mocker.SetConstant<IRefreshContentService>(Mocker.Resolve<RefreshContentService>());
            Mocker.SetConstant<IAddGameService>(Mocker.Resolve<AddGameService>());
            Mocker.SetConstant<IRefreshGameService>(Mocker.Resolve<RefreshGameService>());
            Mocker.SetConstant<IContentMonitoredService>(Mocker.Resolve<ContentMonitoredService>());

            // What the application does when a Game is added, then once it is scanned
            HandleWith<GameAddedEvent>(Mocker.Resolve<GameAddedHandler>().Handle);
            HandleWith<GameScanSkippedEvent>(Mocker.Resolve<GameScannedHandler>().Handle);
            HandleWith<ContentImportedEvent>(e => _monitoredAtLink.Add(Mocker.Resolve<IGameService>().GetGame(e.ImportedContent.GameId).Monitored));

            GivenIgdb(TunicId, "Tunic", 2022, PcId, Ps2Id);
            GivenIgdb(OkamiId, "Okami", 2006, Ps2Id);
        }

        private void HandleWith<TEvent>(Action<TEvent> handle)
            where TEvent : class, NzbDrone.Common.Messaging.IEvent
        {
            Mocker.GetMock<IEventAggregator>().Setup(s => s.PublishEvent(It.IsAny<TEvent>())).Callback(handle);
        }

        // A new answer each time, with a DLC on each Platform
        private void GivenIgdb(int igdbId, string title, int year, params int[] platformIds)
        {
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(igdbId))
                  .Returns(() => Tuple.Create(
                      new Game
                      {
                          IgdbId = igdbId,
                          Title = title,
                          CleanTitle = title.ToLowerInvariant(),
                          SortTitle = title,
                          Year = year,
                          Monitored = true,
                          Ports = platformIds.Select(id => new Port { PlatformId = id, Monitored = true }).ToList()
                      },
                      platformIds.SelectMany(id => new[]
                      {
                          new Content { PlatformId = id, IgdbId = igdbId, Title = title, ContentNumber = Content.BaseGameNumber, ReleaseDate = new DateTime(year, 1, 1) },
                          new Content { PlatformId = id, IgdbId = igdbId + 1000, Title = title + " DLC", ReleaseDate = new DateTime(year, 1, 1) }
                      }).ToList()));
        }

        private static LibraryImportElement Choose(int platformId, string name, int igdbId)
        {
            return new LibraryImportElement { PlatformId = platformId, Name = name, IgdbId = igdbId };
        }

        private Dictionary<string, (string Text, DateTime WrittenAt)> ReadDisk()
        {
            return LibraryFiles.ToDictionary(file => file, file => (File.ReadAllText(GetPath(file)), File.GetLastWriteTimeUtc(GetPath(file))));
        }

        // Whatever the import does, the disk stays as it is and nothing is searched or scanned
        private List<LibraryImportElement> Import(params LibraryImportElement[] elements)
        {
            var disk = ReadDisk();

            Subject.Execute(new LibraryImportCommand { Elements = elements.ToList() });

            ReadDisk().Should().BeEquivalentTo(disk);
            VerifyNothingStarted();

            return elements.ToList();
        }

        private void VerifyNothingStarted()
        {
            Mocker.GetMock<IManageCommandQueue>().Invocations.Should().BeEmpty();
            Mocker.GetMock<IDiskScanService>().Verify(v => v.Scan(It.IsAny<List<Game>>()), Times.Never());
        }

        private static void VerifyImported(LibraryImportElement element)
        {
            element.Reason.Should().BeNull();
            element.Result.Should().Be(LibraryImportResult.Imported);
        }

        private static void VerifyFailed(LibraryImportElement element, string reason)
        {
            element.Result.Should().Be(LibraryImportResult.Failed);
            element.Reason.Should().Contain(reason);
        }

        private Game FindGame(int igdbId)
        {
            return Mocker.Resolve<IGameRepository>().FindByIgdbId(igdbId);
        }

        private List<(int PlatformId, int Number)> GetMonitoredContents(Game game)
        {
            return Mocker.Resolve<IContentRepository>().GetContents(game.Id).Where(c => c.Monitored).Select(c => (c.PlatformId, c.ContentNumber)).ToList();
        }

        private void VerifyResult(CommandResult result, Times times)
        {
            Mocker.GetMock<ICommandResultReporter>().Verify(v => v.Report(result), times);
        }

        [Test]
        public void should_list_what_no_game_has()
        {
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");
            GivenFiles("ps2/Celeste (2018).iso",
                "ps2/Hades (2020).iso",
                "ps2/Okami.iso",
                "ps2/Tunic (2022)/tunic.cue",
                "ps2/Tunic (2022)/tunic.bin",
                "ps2/notes.txt",
                $"ps2/{DiskElementTransferService.ReplacedPrefix}0123456789abcdef/Hades (2020).iso",
                "pc/Hades (2020)/hades.exe");

            var folder = Subject.GetFolder(Ps2Id, false);

            folder.PlatformId.Should().Be(Ps2Id);
            folder.UnusableReason.Should().BeNull();

            var expected = new List<LibraryElement>
            {
                new() { Name = "Hades (2020).iso", Title = "Hades", Year = 2020, Size = 16, GameId = Hades.Id },
                new() { Name = "Okami.iso", Title = "Okami", Size = 9 },
                new() { Name = "Tunic (2022)", IsFolder = true, Title = "Tunic", Year = 2022 }
            };

            folder.Elements.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering());
        }

        [Test]
        public void should_give_the_size_of_the_folders_when_asked()
        {
            GivenFiles("ps2/Tunic (2022)/tunic.cue", "ps2/Tunic (2022)/data/tunic.bin");

            Subject.GetFolder(Ps2Id, true).Elements.Single().Size.Should().Be(18);
        }

        [Test]
        public void should_tell_that_the_game_already_has_a_file()
        {
            GivenLinked(Hades, "ps2/hades-old.iso");
            GivenFiles("ps2/hades-old.iso", "ps2/Hades (2020).iso", "pc/Hades (2020)/hades.exe");

            var element = Subject.GetFolder(Ps2Id, false).Elements.Single();

            element.GameId.Should().Be(Hades.Id);
            element.HasFile.Should().BeTrue();
            Subject.GetFolder(PcId, false).Elements.Single().HasFile.Should().BeFalse();
        }

        [TestCase("Hades.iso", true)]
        [TestCase("Hades (1993).iso", false)]
        [TestCase("Doom.iso", false)]
        [TestCase("Cinema Simulator 2027.iso", true)]
        public void should_only_propose_the_one_game_that_the_name_designates(string name, bool isProposed)
        {
            GivenGame("Doom", 1993, Ps2Id);
            GivenGame("Doom", 2016, Ps2Id);
            GivenGame("Cinema Simulator 2027", 2026, Ps2Id);
            GivenFiles("ps2/" + name);

            Subject.GetFolder(Ps2Id, false).Elements.Single().GameId.HasValue.Should().Be(isProposed);
        }

        [Test]
        public void should_give_the_reason_when_the_folder_cannot_be_used()
        {
            GivenLinked(Hades, "ps2/Hades (2020).iso");
            Directory.CreateDirectory(GetPath("ps2"));
            Subject.GetFolder(Ps2Id, false).UnusableReason.Should().Contain("may not be plugged in");

            Directory.Delete(GetPath("ps2"), true);
            Subject.GetFolder(Ps2Id, false).UnusableReason.Should().Contain("does not exist");

            GivenNoPlatformFolder(Ps2Id);
            Subject.GetFolder(Ps2Id, false).UnusableReason.Should().Contain("No folder is set");
            Subject.GetFolder(Ps2Id, false).Elements.Should().BeEmpty();
        }

        [Test]
        public void should_link_the_element_of_a_game_of_the_library([Values] bool isMonitored)
        {
            Hades.Monitored = isMonitored;
            Mocker.Resolve<IGameRepository>().Update(Hades);
            GivenFiles("ps2/whatever.iso", "ps2/Hades (2020).iso");

            VerifyImported(Import(Choose(Ps2Id, "whatever.iso", Hades.IgdbId)).Single());

            GetLinkedName(Hades, Ps2Id).Should().Be("whatever.iso");
            GetLinkedName(Hades, PcId).Should().BeNull();
            Files.Should().ContainSingle().Which.Criteria.Should().BeNull();
            FindGame(Hades.IgdbId).Monitored.Should().Be(isMonitored);
            Mocker.GetMock<IProvideGameInfo>().Verify(v => v.GetGameInfo(It.IsAny<int>()), Times.Never());
        }

        [TestCase("Tunic (2022)/tunic (Disc 1).iso", "Tunic (2022)/tunic (Disc 2).iso", "Tunic (2022)")]
        [TestCase("tunic.iso", "tunic.srm", "tunic.iso")]
        public void should_add_a_game_and_link_its_element(string file, string otherFile, string name)
        {
            GivenFiles("ps2/" + file, "ps2/" + otherFile);

            VerifyImported(Import(Choose(Ps2Id, name, TunicId)).Single());

            var tunic = FindGame(TunicId);

            GetLinkedName(tunic, Ps2Id).Should().Be(name);
            GetLinkedName(tunic, PcId).Should().BeNull();
            Mocker.Resolve<IContentRepository>().GetContents(tunic.Id).Should().HaveCount(4);
            VerifyResult(CommandResult.Indeterminate, Times.Never());
            VerifyResult(CommandResult.Unsuccessful, Times.Never());
        }

        // A monitored Game without a file would be downloaded
        [Test]
        public void should_only_monitor_the_port_of_the_element_and_once_it_is_linked()
        {
            GivenFiles("ps2/tunic.iso");

            Import(Choose(Ps2Id, "tunic.iso", TunicId));

            var tunic = FindGame(TunicId);

            _monitoredAtLink.Should().Equal(false);
            tunic.Monitored.Should().BeTrue();
            tunic.MonitorNewItems.Should().Be(NewItemMonitorTypes.None);
            tunic.Ports.Where(p => p.Monitored).Select(p => p.PlatformId).Should().Equal(Ps2Id);
            GetMonitoredContents(tunic).Should().Equal((Ps2Id, Content.BaseGameNumber));
        }

        [Test]
        public void should_end_the_addition_of_the_game()
        {
            GivenFiles("ps2/tunic.iso");

            Import(Choose(Ps2Id, "tunic.iso", TunicId));

            FindGame(TunicId).AddOptions.Should().BeNull();
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.Is<GameUpdatedEvent>(e => e.Game.IgdbId == TunicId)), Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.Is<GameAddCompletedEvent>(e => e.Game.IgdbId == TunicId && e.Game.Monitored)), Times.Once());
        }

        // A scan would have linked the other one
        [Test]
        public void should_link_the_chosen_element_and_not_the_one_that_has_the_name_of_the_game()
        {
            GivenFiles("ps2/old dump.iso", "ps2/Tunic (2022).iso", "pc/Tunic (2022)/tunic.exe");

            Import(Choose(Ps2Id, "old dump.iso", TunicId));

            GetLinkedName(FindGame(TunicId), Ps2Id).Should().Be("old dump.iso");
            Files.Should().ContainSingle();
        }

        [TestCase(null, "It is not the name")]
        [TestCase("", "It is not the name")]
        [TestCase("..", "It is not the name")]
        [TestCase("../pc/Hades.exe", "It is not the name")]
        [TestCase("..\\pc\\Hades.exe", "It is not the name")]
        [TestCase("Okami/okami.iso", "It is not the name")]
        [TestCase("missing.iso", "No game has this name")]
        [TestCase("notes.txt", "No game has this name")]
        [TestCase(DiskElementTransferService.ReplacedPrefix + "0123456789abcdef", "No game has this name")]
        [TestCase("Celeste (2018).iso", "already linked to Celeste")]
        [TestCase("Artbook", "No game file was found")]
        public void should_refuse_an_element_and_add_nothing(string name, string reason)
        {
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");
            GivenFiles("ps2/Celeste (2018).iso", "ps2/notes.txt", "ps2/Okami/okami.iso", "ps2/Artbook/cover.png", "pc/Hades.exe");
            GivenFiles($"ps2/{DiskElementTransferService.ReplacedPrefix}0123456789abcdef/Hades (2020).iso");

            VerifyFailed(Import(Choose(Ps2Id, name, TunicId)).Single(), reason);

            FindGame(TunicId).Should().BeNull();
            Files.Should().ContainSingle();
            VerifyResult(CommandResult.Unsuccessful, Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_a_full_path()
        {
            GivenFiles("ps2/tunic.iso");

            VerifyFailed(Import(Choose(Ps2Id, GetPath("ps2/tunic.iso"), TunicId)).Single(), "It is not the name");

            FindGame(TunicId).Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(PlatformFolderState.NotSet, "No folder is set")]
        [TestCase(PlatformFolderState.Missing, "does not exist")]
        [TestCase(PlatformFolderState.Unplugged, "may not be plugged in")]
        public void should_refuse_a_folder_that_cannot_be_used(PlatformFolderState state, string reason)
        {
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            if (state == PlatformFolderState.NotSet)
            {
                GivenNoPlatformFolder(Ps2Id);
            }
            else if (state == PlatformFolderState.Missing)
            {
                Directory.Delete(GetPath("ps2"), true);
            }

            VerifyFailed(Import(Choose(Ps2Id, "tunic.iso", TunicId)).Single(), reason);

            FindGame(TunicId).Should().BeNull();
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_add_a_game_that_igdb_does_not_list_on_the_platform()
        {
            GivenFiles("pc/Okami/okami.exe");

            VerifyFailed(Import(Choose(PcId, "Okami", OkamiId)).Single(), "IGDB does not list Okami on PC");

            FindGame(OkamiId).Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        // It came out on this Platform since its last refresh
        [Test]
        public void should_read_a_game_again_when_it_does_not_have_the_port([Values] bool hasNewPort)
        {
            var game = GivenGame("Okami", 2006, Ps2Id);

            GivenIgdb(game.IgdbId, "Okami", 2006, hasNewPort ? [PcId, Ps2Id] : [Ps2Id]);
            GivenFiles("pc/Okami/okami.exe", "pc/Okami/okami.bin");

            var element = Import(Choose(PcId, "Okami", game.IgdbId)).Single();

            // One for the contents that the refresh found, one for the refusal
            ExceptionVerification.ExpectedWarns(hasNewPort ? 1 : 2);

            if (hasNewPort)
            {
                VerifyImported(element);
                GetLinkedName(game, PcId).Should().Be("Okami");
                return;
            }

            VerifyFailed(element, "IGDB does not list Okami on PC");
            Files.Should().BeEmpty();
        }

        // Even when the file is no longer there: only a scan decides that
        [Test]
        public void should_never_replace_the_file_of_a_game([Values] bool isOnDisk)
        {
            GivenLinked(Hades, "ps2/hades-old.iso");
            GivenFiles("ps2/Hades (2020).iso");

            if (isOnDisk)
            {
                GivenFiles("ps2/hades-old.iso");
            }

            VerifyFailed(Import(Choose(Ps2Id, "Hades (2020).iso", Hades.IgdbId)).Single(), "Hades already has a file");

            GetLinkedName(Hades, Ps2Id).Should().Be("hades-old.iso");
            Files.Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_link_the_same_game_on_two_platforms()
        {
            GivenFiles("ps2/tunic.iso", "pc/tunic/tunic.exe", "pc/tunic/tunic.bin");

            Import(Choose(Ps2Id, "tunic.iso", TunicId), Choose(PcId, "tunic", TunicId)).ForEach(VerifyImported);

            var tunic = FindGame(TunicId);

            GetLinkedName(tunic, Ps2Id).Should().Be("tunic.iso");
            GetLinkedName(tunic, PcId).Should().Be("tunic");
            GetMonitoredContents(tunic).Should().BeEquivalentTo([(PcId, Content.BaseGameNumber), (Ps2Id, Content.BaseGameNumber)]);
            Mocker.GetMock<IProvideGameInfo>().Verify(v => v.GetGameInfo(TunicId), Times.Once());
        }

        [Test]
        public void should_refuse_a_second_element_for_the_same_game()
        {
            GivenFiles("ps2/tunic.iso", "ps2/tunic (Europe).iso");

            var elements = Import(Choose(Ps2Id, "tunic.iso", TunicId), Choose(Ps2Id, "tunic (Europe).iso", TunicId));

            VerifyImported(elements[0]);
            VerifyFailed(elements[1], "Tunic already has a file");
            GetLinkedName(FindGame(TunicId), Ps2Id).Should().Be("tunic.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_the_same_element_for_a_second_game()
        {
            GivenFiles("ps2/tunic.iso");

            var elements = Import(Choose(Ps2Id, "tunic.iso", TunicId), Choose(Ps2Id, "tunic.iso", OkamiId));

            VerifyImported(elements[0]);
            VerifyFailed(elements[1], "already linked to Tunic");
            FindGame(OkamiId).Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_import_the_other_elements_after_a_failure()
        {
            Mocker.GetMock<IProvideGameInfo>().Setup(s => s.GetGameInfo(8)).Throws(new GameNotFoundException(8, "IGDB has no entry 8"));
            Mocker.GetMock<IProvideGameInfo>().Setup(s => s.GetGameInfo(9)).Throws(new InvalidOperationException("Unexpected"));
            GivenFiles("ps2/a.iso", "ps2/b.iso", "ps2/c.iso");

            var elements = Import(Choose(Ps2Id, "a.iso", 8), Choose(Ps2Id, "b.iso", 9), Choose(Ps2Id, "c.iso", TunicId));

            VerifyFailed(elements[0], "IGDB has no entry 8");
            VerifyFailed(elements[1], "Unexpected");
            VerifyImported(elements[2]);
            VerifyResult(CommandResult.Indeterminate, Times.Once());
            ExceptionVerification.ExpectedWarns(1);
            ExceptionVerification.ExpectedErrors(1);
        }

        // IGDB answers for the first one while the user deletes the second one
        [Test]
        public void should_refuse_an_element_that_left_after_the_folder_was_read()
        {
            GivenFiles("ps2/okami.iso", "ps2/tunic.iso");
            Mocker.GetMock<IProvideGameInfo>().Setup(s => s.GetGameInfo(8)).Callback(() => File.Delete(GetPath("ps2/tunic.iso"))).Throws(new GameNotFoundException(8, "Gone"));

            var command = new LibraryImportCommand { Elements = [Choose(Ps2Id, "okami.iso", 8), Choose(Ps2Id, "tunic.iso", TunicId)] };

            Subject.Execute(command);

            VerifyFailed(command.Elements[1], "No game has this name");
            FindGame(TunicId).Should().BeNull();
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_keep_a_game_without_monitoring_it_when_its_element_cannot_be_linked()
        {
            var realImport = Mocker.Resolve<IImportApprovedContents>();
            var import = new Mock<IImportApprovedContents>();

            import.Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), false, null, ImportMode.Auto))
                  .Returns<List<ImportDecision>, bool, object, ImportMode>((decisions, _, _, _) => [new ImportResult(decisions.Single(), "The database is locked")]);
            Mocker.SetConstant(import.Object);
            GivenFiles("ps2/tunic.iso");

            VerifyFailed(Import(Choose(Ps2Id, "tunic.iso", TunicId)).Single(), "The database is locked. Tunic was added to the library, and is not monitored");

            var tunic = FindGame(TunicId);

            tunic.Monitored.Should().BeFalse();
            tunic.Ports.Should().NotContain(p => p.Monitored);
            tunic.AddOptions.Should().BeNull();
            GetMonitoredContents(tunic).Should().BeEmpty();
            Files.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);

            // The user tries again
            import.Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), false, null, ImportMode.Auto))
                  .Returns<List<ImportDecision>, bool, object, ImportMode>((decisions, _, _, _) => realImport.Import(decisions, false));

            VerifyImported(Import(Choose(Ps2Id, "tunic.iso", TunicId)).Single());
            GetLinkedName(tunic, Ps2Id).Should().Be("tunic.iso");
        }

        // The interface sends back what it received
        [Test]
        public void should_forget_the_result_of_a_previous_import()
        {
            GivenFiles("ps2/tunic.iso");

            var element = Choose(Ps2Id, "tunic.iso", TunicId);

            element.Result = LibraryImportResult.Failed;
            element.Reason = "Old";

            VerifyImported(Import(element).Single());
        }
    }
}
