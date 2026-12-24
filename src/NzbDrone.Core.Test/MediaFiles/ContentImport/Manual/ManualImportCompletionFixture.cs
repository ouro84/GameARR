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
using NzbDrone.Core.Qualities;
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
                Quality = new QualityModel(Quality.HDTV720p),
                DownloadId = downloadId
            };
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
    }
}
