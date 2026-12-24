using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ContentImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport
{
    [TestFixture]
    public class MultiPortImportFixture : CoreTest<CompletedDownloadService>
    {
        private const string Title = "Friends.S01-S03.1080p.BluRay.x264-GRP";

        private Game _game;
        private List<Content> _contents;
        private string _root;
        private List<string> _files;
        private TrackedDownload _trackedDownload;

        [SetUp]
        public void Setup()
        {
            _game = new Game
            {
                Id = 1,
                Title = "Friends",
                CleanTitle = "friends",
                QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() },
                Path = @"C:\TV\Friends".AsOsAgnostic()
            };

            _contents = Enumerable.Range(1, 3)
                .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Content { Id = (s * 10) + e, GameId = 1, PlatformId = s, ContentNumber = e }))
                .ToList();

            _root = Path.Combine(@"C:\Downloads".AsOsAgnostic(), Title);

            _files = _contents.Select(e => Path.Combine(_root, $"Port {e.PlatformId}", $"Friends.S{e.PlatformId:00}E{e.ContentNumber:00}.1080p.BluRay.x264-GRP.mkv")).ToList();

            _trackedDownload = new TrackedDownload
            {
                State = TrackedDownloadState.ImportPending,
                DownloadItem = new DownloadClientItem
                {
                    Title = Title,
                    DownloadId = "abc",
                    Status = DownloadItemStatus.Completed,
                    OutputPath = new OsPath(_root),
                    DownloadClientInfo = new DownloadClientItemClientInfo()
                },
                RemoteContent = new RemoteContent
                {
                    Game = _game,
                    Contents = _contents,
                    ParsedContentInfo = Parser.Parser.ParseTitle(Title)
                }
            };

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.FindContent(1, It.IsAny<int>(), It.IsAny<int>()))
                  .Returns<int, int, int>((_, s, e) => _contents.SingleOrDefault(x => x.PlatformId == s && x.ContentNumber == e));

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(1, It.IsAny<int>()))
                  .Returns<int, int>((_, s) => _contents.Where(x => x.PlatformId == s).ToList());

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(1))
                  .Returns(() => _contents);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game> { _game });

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<ContentHistory>());

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByContentId(It.IsAny<int>()))
                  .Returns(new List<ContentHistory>());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.FilterExistingFiles(It.IsAny<List<string>>(), It.IsAny<Game>()))
                  .Returns<List<string>, Game>((f, _) => f);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Add(It.IsAny<ContentFile>()))
                  .Returns<ContentFile>(f => f);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Setup(s => s.UpgradeContentFile(It.IsAny<ContentFile>(), It.IsAny<LocalContent>(), It.IsAny<bool>()))
                  .Returns(new ContentFileMoveResult());

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Game>(), It.IsAny<string>()))
                  .Returns(DetectSampleResult.NotSample);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_root))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFileSize(It.IsAny<string>()))
                  .Returns(1000000000);

            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.GetVideoFiles(_root, true))
                  .Returns(() => _files.ToArray());

            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());

            Mocker.GetMock<IProvideImportItemService>()
                  .Setup(s => s.ProvideImportItem(It.IsAny<DownloadClientItem>(), It.IsAny<DownloadClientItem>()))
                  .Returns<DownloadClientItem, DownloadClientItem>((i, _) => i);

            Mocker.SetConstant<IParsingService>(Mocker.Resolve<ParsingService>());

            Mocker.SetConstant<IEnumerable<IAggregateLocalContent>>(new IAggregateLocalContent[]
            {
                Mocker.Resolve<AggregateReleaseInfo>(),
                Mocker.Resolve<AggregateQuality>(),
                Mocker.Resolve<AggregateContents>()
            });

            Mocker.SetConstant<IAggregationService>(Mocker.Resolve<AggregationService>());

            Mocker.SetConstant<IEnumerable<IImportDecisionEngineSpecification>>(new IImportDecisionEngineSpecification[]
            {
                Mocker.Resolve<FullPortSpecification>(),
                Mocker.Resolve<MultiPortPackSpecification>(),
                Mocker.Resolve<MatchesFolderSpecification>(),
                Mocker.Resolve<MatchesGrabSpecification>(),
                Mocker.Resolve<AlreadyImportedSpecification>(),
                Mocker.Resolve<UpgradeSpecification>()
            });

            Mocker.SetConstant<IMakeImportDecision>(Mocker.Resolve<ImportDecisionMaker>());
            Mocker.SetConstant<IImportApprovedContents>(Mocker.Resolve<ImportApprovedContents>());
            Mocker.SetConstant<IDownloadedContentsImportService>(Mocker.Resolve<DownloadedContentsImportService>());
        }

        [Test]
        public void should_import_every_port_of_a_completed_multi_port_download()
        {
            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeContentFile(It.IsAny<ContentFile>(), It.IsAny<LocalContent>(), It.IsAny<bool>()), Times.Exactly(6));

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }

        [Test]
        public void should_not_import_file_without_port_from_multi_port_download()
        {
            var badFile = Path.Combine(_root, "Friends.E02.1080p.BluRay.x264-GRP.mkv");
            _files.Add(badFile);

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeContentFile(It.IsAny<ContentFile>(), It.Is<LocalContent>(l => l.Path == badFile), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeContentFile(It.IsAny<ContentFile>(), It.IsAny<LocalContent>(), It.IsAny<bool>()), Times.Exactly(6));
        }

        [Test]
        public void should_report_file_without_port_when_its_contents_are_missing_from_multi_port_download()
        {
            _files.RemoveAll(f => f.Contains("S03E02"));
            _files.Add(Path.Combine(_root, "Friends.E02.1080p.BluRay.x264-GRP.mkv"));

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            ExceptionVerification.ExpectedWarns(1);
            _trackedDownload.StatusMessages
                            .Should().Contain(m => m.Title.StartsWith("Friends.E02") &&
                                                   m.Messages.Any(x => x.Contains("multi-season pack")));
        }

        [Test]
        public void should_import_available_ports_when_download_lists_more_ports_than_game_has()
        {
            _trackedDownload.DownloadItem.Title = "Friends.S01-S05.1080p.BluRay.x264-GRP";
            _trackedDownload.RemoteContent.ParsedContentInfo = Parser.Parser.ParseTitle(_trackedDownload.DownloadItem.Title);

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeContentFile(It.IsAny<ContentFile>(), It.IsAny<LocalContent>(), It.IsAny<bool>()), Times.Exactly(6));

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }

        [Test]
        public void should_not_replace_better_existing_files_from_multi_port_download()
        {
            foreach (var content in _contents.Where(e => e.PlatformId == 1))
            {
                content.ContentFileId = content.Id;
                content.ContentFile = new LazyLoaded<ContentFile>(new ContentFile { Id = content.Id, Quality = new QualityModel(Quality.Bluray2160p) });
            }

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeContentFile(It.IsAny<ContentFile>(), It.Is<LocalContent>(l => l.Contents.Any(e => e.PlatformId == 1)), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeContentFile(It.IsAny<ContentFile>(), It.IsAny<LocalContent>(), It.IsAny<bool>()), Times.Exactly(4));

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
