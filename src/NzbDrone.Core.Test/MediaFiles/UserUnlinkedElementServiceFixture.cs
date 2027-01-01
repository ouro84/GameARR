using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.LibraryImport;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    // A scan has linked an element to Hades from its name, and the user takes it back. The disk never changes.
    [TestFixture]
    public class UserUnlinkedElementServiceFixture : LibraryTest<UserUnlinkedElementService>
    {
        private const string HadesName = "Hades (2020).iso";

        private List<UserUnlinkedElement> UnlinkedElements => Mocker.Resolve<IUserUnlinkedElementRepository>().All().ToList();

        private List<ContentHistory> History => Mocker.Resolve<IHistoryRepository>().All().ToList();

        [SetUp]
        public void Setup()
        {
            UseRealImport();
            GivenRecycleBin();

            Mocker.GetMock<IConfigService>().SetupGet(s => s.RescanAfterRefresh).Returns(RescanAfterRefreshType.Always);
            Mocker.GetMock<IAutoTaggingService>().Setup(s => s.GetTagChanges(It.IsAny<Game>())).Returns(new AutoTaggingChanges());

            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());
            Mocker.SetConstant<IMediaFileTableCleanupService>(Mocker.Resolve<MediaFileTableCleanupService>());
            Mocker.SetConstant<IAbandonedElementService>(Mocker.Resolve<AbandonedElementService>());
            Mocker.SetConstant<IDiskScanService>(Mocker.Resolve<DiskScanService>());
            Mocker.SetConstant<IRefreshContentService>(Mocker.Resolve<RefreshContentService>());

            WhenFileIsDeleted();
            Mocker.GetMock<IEventAggregator>()
                  .Setup(s => s.PublishEvent(It.IsAny<GameContentsMonitoredChangedEvent>()))
                  .Callback<GameContentsMonitoredChangedEvent>(e => Mocker.Resolve<GameService>().Handle(e));
        }

        private void WhenFileIsDeleted(Action next = null)
        {
            Mocker.GetMock<IEventAggregator>()
                  .Setup(s => s.PublishEvent(It.IsAny<ContentFileDeletedEvent>()))
                  .Callback<ContentFileDeletedEvent>(e =>
                  {
                      Mocker.Resolve<ContentService>().Handle(e);
                      Mocker.Resolve<HistoryService>().Handle(e);
                      next?.Invoke();
                  });
        }

        private ContentFile GivenLinkedByScan(string name = HadesName, bool isFolder = false)
        {
            GivenFiles(isFolder ? [$"ps2/{name}/hades.cue", $"ps2/{name}/hades.bin", $"ps2/{name}/{name}.m3u"] : [$"ps2/{name}"]);
            Scan();
            GetLinkedName(Hades, Ps2Id).Should().Be(name);

            return Files.Single(f => f.RelativePath == name);
        }

        private void Scan()
        {
            Mocker.Resolve<IDiskScanService>().Scan([Hades, Celeste]);
        }

        private void Refresh()
        {
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(Hades.IgdbId))
                  .Returns(() => Tuple.Create(
                      new Game
                      {
                          IgdbId = Hades.IgdbId,
                          Title = Hades.Title,
                          CleanTitle = Hades.CleanTitle,
                          SortTitle = Hades.SortTitle,
                          TitleSlug = Hades.TitleSlug,
                          Year = Hades.Year,
                          Ports = [new Port { PlatformId = PcId, Monitored = true }, new Port { PlatformId = Ps2Id, Monitored = true }]
                      },
                      new List<Content>
                      {
                          new() { PlatformId = PcId, IgdbId = Hades.IgdbId, Title = Hades.Title, ContentNumber = Content.BaseGameNumber },
                          new() { PlatformId = Ps2Id, IgdbId = Hades.IgdbId, Title = Hades.Title, ContentNumber = Content.BaseGameNumber }
                      }));

            Mocker.Resolve<RefreshGameService>().Execute(new RefreshGameCommand([Hades.Id]));
        }

        // The files and the folders, with their dates
        private Dictionary<string, (string Bytes, DateTime WrittenAt)> ReadDisk()
        {
            return Directory.GetFileSystemEntries(Library, "*", SearchOption.AllDirectories)
                .ToDictionary(path => path, path => (File.Exists(path) ? Convert.ToBase64String(File.ReadAllBytes(path)) : null, File.GetLastWriteTimeUtc(path)));
        }

        private void VerifyRefused(ContentFile file, string reason)
        {
            var exception = Assert.Throws<NzbDroneClientException>(() => Subject.Unlink(file));

            exception.StatusCode.Should().Be(HttpStatusCode.Conflict);
            exception.Message.Should().Contain(file.RelativePath).And.Contain(reason);
            GetLinkedName(Hades, Ps2Id).Should().Be(file.RelativePath);
            GetContent(Hades, Ps2Id).Monitored.Should().BeTrue();
            UnlinkedElements.Should().BeEmpty();
            History.Should().BeEmpty();
            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_only_change_the_database([Values] bool isFolder)
        {
            GivenFiles("ps2/Celeste (2018).iso", "ps2/Tunic (2022).iso");

            var file = GivenLinkedByScan(isFolder ? "Hades (2020)" : HadesName, isFolder);
            var disk = ReadDisk();

            Subject.Unlink(file);
            Scan();

            ReadDisk().Should().BeEquivalentTo(disk);
            BinFiles.Should().BeEmpty();
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            Files.Should().ContainSingle();
        }

        [Test]
        public void should_say_in_the_history_that_the_file_was_unlinked()
        {
            Subject.Unlink(GivenLinkedByScan());

            var history = History.Should().ContainSingle().Subject;

            history.EventType.Should().Be(ContentHistoryEventType.ContentFileDeleted);
            history.ContentId.Should().Be(GetContent(Hades, Ps2Id).Id);
            history.SourceTitle.Should().Be(GetPath($"ps2/{HadesName}"));
            history.Data["reason"].Should().Be("Unlinked");
        }

        [Test]
        public void should_not_be_linked_again_by_a_scan_or_a_refresh()
        {
            Subject.Unlink(GivenLinkedByScan());

            Scan();
            Refresh();
            Mocker.Resolve<IDiskScanService>().Scan([Hades]);

            Files.Should().BeEmpty();
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            GetContent(Hades, Ps2Id).Monitored.Should().BeFalse();
        }

        [Test]
        public void should_not_be_linked_again_by_a_scan_that_runs_at_the_same_time()
        {
            var file = GivenLinkedByScan();

            WhenFileIsDeleted(Scan);
            Subject.Unlink(file);

            Files.Should().BeEmpty();
        }

        [Test]
        public void should_not_be_linked_again_under_another_case()
        {
            WindowsOnly();

            Subject.Unlink(GivenLinkedByScan());
            File.Move(GetPath($"ps2/{HadesName}"), GetPath("ps2/HADES (2020).iso"));
            Scan();

            Files.Should().BeEmpty();
        }

        [Test]
        public void should_let_a_scan_link_another_element()
        {
            Subject.Unlink(GivenLinkedByScan());
            GivenFiles("ps2/Hades (2020).chd");
            Scan();

            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).chd");
            UnlinkedElements.Should().ContainSingle().Which.Name.Should().Be(HadesName);
        }

        [Test]
        public void should_be_offered_to_the_import_of_a_library()
        {
            Subject.Unlink(GivenLinkedByScan());

            Mocker.Resolve<LibraryImportService>().GetFolder(Ps2Id, false).Elements.Should().ContainSingle().Which.Name.Should().Be(HadesName);
        }

        [Test]
        public void should_be_linked_to_the_game_chosen_in_the_import_of_a_library()
        {
            Subject.Unlink(GivenLinkedByScan());

            var element = new LibraryImportElement { PlatformId = Ps2Id, Name = HadesName, IgdbId = Celeste.IgdbId };

            Mocker.Resolve<LibraryImportService>().Execute(new LibraryImportCommand { Elements = [element] });

            element.Reason.Should().BeNull();
            GetLinkedName(Celeste, Ps2Id).Should().Be(HadesName);
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            UnlinkedElements.Should().BeEmpty();
        }

        [Test]
        public void should_be_linked_to_the_game_chosen_in_a_manual_import()
        {
            Mocker.SetConstant<ICustomFormatCalculationService>(Mocker.Resolve<CustomFormatCalculationService>());
            Subject.Unlink(GivenLinkedByScan());

            Mocker.Resolve<ManualImportService>().Execute(new ManualImportCommand
            {
                Files = [new ManualImportFile { Path = GetPath($"ps2/{HadesName}"), GameId = Celeste.Id, ContentIds = [GetContent(Celeste, Ps2Id).Id] }]
            });

            GetLinkedName(Celeste, Ps2Id).Should().Be(HadesName);
            UnlinkedElements.Should().BeEmpty();
        }

        [Test]
        public void should_unlink_all_the_contents_of_the_file()
        {
            var file = GivenLinkedByScan();
            var repository = Mocker.Resolve<IContentRepository>();
            var dlc = repository.Insert(new Content { GameId = Hades.Id, PlatformId = Ps2Id, ContentNumber = 2, IgdbId = 50, Title = "DLC", Monitored = true, ContentFileId = file.Id });

            Subject.Unlink(file);

            foreach (var content in new[] { GetContent(Hades, Ps2Id), repository.Get(dlc.Id) })
            {
                content.ContentFileId.Should().Be(0);
                content.Monitored.Should().BeFalse();
            }

            History.Select(h => h.ContentId).Should().BeEquivalentTo(new[] { GetContent(Hades, Ps2Id).Id, dlc.Id });
            UnlinkedElements.Should().ContainSingle();
        }

        [Test]
        public void should_stop_the_monitoring_of_this_port_only([Values] bool isAutoUnmonitored)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedContents).Returns(isAutoUnmonitored);

            Subject.Unlink(GivenLinkedByScan());

            GetContent(Hades, Ps2Id).Monitored.Should().BeFalse();
            GetContent(Hades, PcId).Monitored.Should().BeTrue();

            var game = Mocker.Resolve<IGameService>().GetGame(Hades.Id);

            game.Monitored.Should().BeTrue();
            game.Ports.Where(p => p.Monitored).Select(p => p.PlatformId).Should().Equal(PcId);
        }

        [Test]
        public void should_not_be_downloaded_again()
        {
            Subject.Unlink(GivenLinkedByScan());

            var release = new RemoteContent { Game = Mocker.Resolve<IGameService>().GetGame(Hades.Id), Contents = [GetContent(Hades, Ps2Id)] };

            Mocker.Resolve<MonitoredContentSpecification>().IsSatisfiedBy(release, new ReleaseDecisionInformation(false, null)).Accepted.Should().BeFalse();
            Mocker.GetMock<IManageCommandQueue>().Invocations.Should().BeEmpty();
        }

        [Test]
        public void should_refuse_when_the_folder_cannot_be_used([Values(PlatformFolderState.Missing, PlatformFolderState.Unplugged, PlatformFolderState.NotSet)] PlatformFolderState state)
        {
            var file = GivenLinkedByScan();

            if (state == PlatformFolderState.NotSet)
            {
                GivenNoPlatformFolder(Ps2Id);
            }
            else
            {
                Directory.Delete(GetPath("ps2"), true);
            }

            if (state == PlatformFolderState.Unplugged)
            {
                Directory.CreateDirectory(GetPath("ps2"));
            }

            Mocker.Resolve<IPlatformPathService>().GetState(Ps2Id).Should().Be(state);
            VerifyRefused(file, Mocker.Resolve<IPlatformPathService>().FindUnusableReason(Ps2Id));
        }

        // As during its replacement
        [Test]
        public void should_refuse_when_the_element_is_away()
        {
            var file = GivenLinkedByScan();

            GivenFiles("ps2/Tunic (2022).iso");
            File.Delete(GetPath($"ps2/{HadesName}"));

            VerifyRefused(file, "not in the folder");
        }

        // The last file of the platform: nothing linked says any more that the folder should not be empty
        [Test]
        public void should_be_remembered_while_the_disk_is_unplugged([Values] bool isMissing)
        {
            Subject.Unlink(GivenLinkedByScan());
            Directory.Move(GetPath("ps2"), GetPath("unplugged"));

            if (!isMissing)
            {
                Directory.CreateDirectory(GetPath("ps2"));
            }

            Scan();

            if (!isMissing)
            {
                Directory.Delete(GetPath("ps2"));
            }

            Directory.Move(GetPath("unplugged"), GetPath("ps2"));
            Scan();

            Files.Should().BeEmpty();
            UnlinkedElements.Should().ContainSingle();
            ExceptionVerification.IgnoreWarns();
        }

        // The disk is unplugged once the scan has begun
        [Test]
        public void should_be_remembered_when_the_folder_disappears([Values] bool isMissing)
        {
            Subject.Unlink(GivenLinkedByScan());

            var folder = Mocker.Resolve<IPlatformService>().GetFolders().Single(f => f.PlatformId == Ps2Id);

            Directory.Delete(GetPath("ps2"), true);

            if (!isMissing)
            {
                Directory.CreateDirectory(GetPath("ps2"));
            }

            Subject.Clean(folder);

            UnlinkedElements.Should().ContainSingle();
        }

        [Test]
        public void should_be_forgotten_once_it_has_left_the_folder()
        {
            GivenFiles("ps2/Tunic (2022).iso");
            Subject.Unlink(GivenLinkedByScan());

            File.Delete(GetPath($"ps2/{HadesName}"));
            Scan();
            UnlinkedElements.Should().BeEmpty();

            GivenFiles($"ps2/{HadesName}");
            Scan();
            GetLinkedName(Hades, Ps2Id).Should().Be(HadesName);
        }
    }
}
