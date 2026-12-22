using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationServiceFixture : CoreTest<NotificationService>
    {
        private Game _game;
        private Mock<INotification> _notification;

        [SetUp]
        public void Setup()
        {
            _game = new Game { Id = 1, Title = "Game Title", Path = @"C:\TV\Game Title".AsOsAgnostic() };

            _notification = new Mock<INotification>();
            _notification.SetupGet(n => n.Definition).Returns(new NotificationDefinition { Id = 1, Name = "Test", OnImportComplete = true });

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnGrabEnabled(It.IsAny<bool>()))
                  .Returns([_notification.Object]);

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnImportCompleteEnabled(It.IsAny<bool>()))
                  .Returns([_notification.Object]);
        }

        private RemoteEpisode GivenRemoteContent(string title, params int[] platformIds)
        {
            return new RemoteEpisode
            {
                Series = _game,
                ParsedEpisodeInfo = Parser.Parser.ParseTitle(title),
                Episodes = platformIds
                    .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Content { PlatformId = s, ContentNumber = e, Title = $"Content {e}" }))
                    .ToList()
            };
        }

        private string GivenImportCompleteMessage(RemoteEpisode remoteContent)
        {
            ImportCompleteMessage sent = null;
            _notification.Setup(n => n.OnImportComplete(It.IsAny<ImportCompleteMessage>())).Callback<ImportCompleteMessage>(m => sent = m);

            var trackedDownload = new TrackedDownload
            {
                RemoteContent = remoteContent,
                DownloadItem = new DownloadClientItem
                {
                    DownloadClientInfo = new DownloadClientItemClientInfo(),
                    OutputPath = new OsPath(@"C:\Downloads\Game.Title".AsOsAgnostic())
                }
            };

            Subject.Handle(new DownloadCompletedEvent(trackedDownload, _game, remoteContent.Episodes, [new EpisodeFile { RelativePath = "Platform 1/file.mkv" }], null));

            return sent.Message;
        }

        [Test]
        public void should_show_port_range_when_grabbing_multi_port_pack()
        {
            GrabMessage sent = null;
            _notification.Setup(n => n.OnGrab(It.IsAny<GrabMessage>())).Callback<GrabMessage>(m => sent = m);

            Subject.Handle(new ContentGrabbedEvent(GivenRemoteContent("Game.Title.S01-S03.1080p.BluRay.x264-RlsGrp", 1, 2, 3)));

            sent.Message.Should().Be("Game Title - Seasons 1-3 [Bluray-1080p]");
        }

        [Test]
        public void should_list_contents_when_grabbing_single_port()
        {
            GrabMessage sent = null;
            _notification.Setup(n => n.OnGrab(It.IsAny<GrabMessage>())).Callback<GrabMessage>(m => sent = m);

            Subject.Handle(new ContentGrabbedEvent(GivenRemoteContent("Game.Title.S02E01E02.1080p.BluRay.x264-RlsGrp", 2)));

            sent.Message.Should().Be("Game Title - 2x01x02 - Content 1 + Content 2 [Bluray-1080p]");
        }

        [Test]
        public void should_show_port_range_when_multi_port_pack_is_imported()
        {
            GivenImportCompleteMessage(GivenRemoteContent("Game.Title.S01-S03.1080p.BluRay.x264-RlsGrp", 1, 2, 3))
                .Should().Be("Game Title - Seasons 1-3 [Bluray-1080p]");
        }

        [Test]
        public void should_list_ports_when_imported_ports_are_not_contiguous()
        {
            GivenImportCompleteMessage(GivenRemoteContent("Game.Title.S01-S03.1080p.BluRay.x264-RlsGrp", 1, 3))
                .Should().Be("Game Title - Seasons 1, 3 [Bluray-1080p]");
        }

        [Test]
        public void should_show_port_when_port_pack_is_imported()
        {
            GivenImportCompleteMessage(GivenRemoteContent("Game.Title.S02.1080p.BluRay.x264-RlsGrp", 2))
                .Should().Be("Game Title - Season 2 [Bluray-1080p]");
        }
    }
}
