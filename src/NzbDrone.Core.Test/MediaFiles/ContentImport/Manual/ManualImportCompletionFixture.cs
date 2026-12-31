using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Manual
{
    [TestFixture]
    public class ManualImportCompletionFixture : CoreTest<ManualImportService>
    {
        private List<Game> _games;
        private List<DownloadCompletedEvent> _completedEvents;

        [SetUp]
        public void Setup()
        {
            _games = Builder<Game>.CreateListOfSize(2)
                                     .All()
                                     .With(s => s.Path = null)
                                     .TheFirst(1)
                                     .With(s => s.Path = @"C:\Test\TV\Game One".AsOsAgnostic())
                                     .TheNext(1)
                                     .With(s => s.Path = @"C:\Test\TV\Game Two".AsOsAgnostic())
                                     .BuildList();

            _completedEvents = new List<DownloadCompletedEvent>();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(It.IsAny<int>()))
                  .Returns<int>(id => _games.Single(s => s.Id == id));

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContents(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => ids.Select(id => new Content { Id = id, GameId = id }).ToList());

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalContent, DownloadClientItem>((localContent, _) => localContent);

            Mocker.GetMock<IImportApprovedContents>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((decisions, _, _, _) =>
                      decisions.Select(d => new ImportResult(d, new ContentFile { GameId = d.LocalContent.Game.Id })).ToList());

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(It.IsAny<int>()))
                  .Returns(new Platform { Key = "ps2" });

            Mocker.GetMock<IDiskElementService>()
                  .Setup(s => s.Find(It.IsAny<string>(), "ps2"))
                  .Returns<string, string>((path, _) => new DiskElement(path, false));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(false);

            Mocker.GetMock<IEventAggregator>()
                  .Setup(s => s.PublishEvent(It.IsAny<DownloadCompletedEvent>()))
                  .Callback<DownloadCompletedEvent>(e => _completedEvents.Add(e));
        }

        private void GivenTrackedDownload(string downloadId)
        {
            var downloadItem = new DownloadClientItem
            {
                DownloadId = downloadId,
                Title = downloadId,
                OutputPath = new OsPath(@"C:\Test\Downloads\".AsOsAgnostic() + downloadId)
            };

            var trackedDownload = new TrackedDownload
            {
                DownloadItem = downloadItem,
                ImportItem = downloadItem,
                RemoteContent = new RemoteContent { Contents = new List<Content> { new Content() } }
            };

            Mocker.GetMock<ITrackedDownloadService>()
                  .Setup(s => s.Find(downloadId))
                  .Returns(trackedDownload);
        }

        private ManualImportFile GivenFile(int gameId, string downloadId)
        {
            return new ManualImportFile
            {
                Path = @"C:\Test\Downloads\".AsOsAgnostic() + downloadId + "/Game.S01E01.720p.HDTV-Sonarr.mkv",
                GameId = gameId,
                ContentIds = new List<int> { gameId },
                DownloadId = downloadId
            };
        }

        [TestCase(@"C:\Test\Downloads\[SNES] Chrono Trigger (France) [FR].sfc", true)]
        [TestCase(@"C:\Test\TV\Game One\[SNES] Chrono Trigger (France) [FR].sfc", false)]
        public void should_take_a_single_file_from_outside_the_library_for_a_release(string path, bool expected)
        {
            var file = new ManualImportFile { Path = path.AsOsAgnostic(), GameId = 1, ContentIds = [1] };

            Subject.Execute(new ManualImportCommand { Files = [file] });

            Mocker.GetMock<IAggregationService>()
                  .Verify(s => s.Augment(It.Is<LocalContent>(l => l.SceneSource == expected), It.IsAny<DownloadClientItem>()), Times.Once());
        }

        [Test]
        public void should_publish_download_completed_with_the_game_each_download_was_imported_into()
        {
            GivenTrackedDownload("download1");
            GivenTrackedDownload("download2");

            Subject.Execute(new ManualImportCommand
            {
                Files = new List<ManualImportFile>
                {
                    GivenFile(1, "download1"),
                    GivenFile(2, "download2")
                },
                ImportMode = ImportMode.Auto
            });

            _completedEvents.Should().HaveCount(2);
            _completedEvents.Single(e => e.TrackedDownload.DownloadItem.DownloadId == "download1").Game.Id.Should().Be(1);
            _completedEvents.Single(e => e.TrackedDownload.DownloadItem.DownloadId == "download2").Game.Id.Should().Be(2);
        }

        private void VerifyNoImport()
        {
            Mocker.GetMock<IImportApprovedContents>()
                  .Verify(v => v.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()), Times.Never());

            _completedEvents.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_to_link_a_file_to_several_contents()
        {
            GivenTrackedDownload("download1");

            var file = GivenFile(1, "download1");
            file.ContentIds = [1, 2];

            Subject.Execute(new ManualImportCommand { Files = [file], ImportMode = ImportMode.Auto });

            VerifyNoImport();
        }

        [Test]
        public void should_refuse_a_folder_that_holds_a_game_folder()
        {
            GivenTrackedDownload("download1");

            Mocker.GetMock<IDiskElementService>()
                  .Setup(s => s.Find(It.IsAny<string>(), "ps2"))
                  .Returns<string, string>((path, _) => new DiskElement(path, true, null, new ImportRejection(ImportRejectionReason.GameFolder, "Game folder")));

            Subject.Execute(new ManualImportCommand { Files = [GivenFile(1, "download1")], ImportMode = ImportMode.Auto });

            VerifyNoImport();
        }

        [Test]
        public void should_import_the_folder_read_with_the_platform_of_the_content()
        {
            Mocker.GetMock<IDiskElementService>()
                  .Setup(s => s.Find(It.IsAny<string>(), "ps2"))
                  .Returns(new DiskElement(@"C:\Test\Downloads\Game".AsOsAgnostic(), true));

            Subject.Execute(new ManualImportCommand { Files = [GivenFile(1, null)], ImportMode = ImportMode.Auto });

            Mocker.GetMock<IImportApprovedContents>()
                  .Verify(v => v.Import(It.Is<List<ImportDecision>>(l => l.Single().LocalContent.IsFolder && l.Single().LocalContent.Path.EndsWith("Game")), It.IsAny<bool>(), null, ImportMode.Auto), Times.Once());
        }
    }
}
