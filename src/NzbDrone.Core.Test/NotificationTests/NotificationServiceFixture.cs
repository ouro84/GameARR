using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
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
            _game = new Game { Id = 1, Title = "Game Title" };
            GivenPlatformFolders(@"C:\Games\pc".AsOsAgnostic());

            _notification = new Mock<INotification>();
            _notification.SetupGet(n => n.Definition).Returns(new NotificationDefinition { Id = 1, Name = "Test", OnImportComplete = true });

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnGrabEnabled(It.IsAny<bool>()))
                  .Returns([_notification.Object]);

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnImportCompleteEnabled(It.IsAny<bool>()))
                  .Returns([_notification.Object]);
        }

        private RemoteContent GivenRemoteContent(params int[] platformIds)
        {
            return new RemoteContent
            {
                Game = _game,
                ParsedContentInfo = new ParsedContentInfo { Criteria = new ReleaseCriteria { Regions = [Region.Europe] } },
                Contents = platformIds
                    .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Content { PlatformId = s, ContentNumber = e, Title = $"Content {e}" }))
                    .ToList()
            };
        }

        private string GivenImportCompleteMessage(RemoteContent remoteContent)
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

            Subject.Handle(new DownloadCompletedEvent(trackedDownload, _game, remoteContent.Contents, [new ContentFile { PlatformId = 1, RelativePath = "file.mkv" }], null));

            return sent.Message;
        }

        [Test]
        public void should_show_the_ports_when_grabbing_several_ports()
        {
            GrabMessage sent = null;
            _notification.Setup(n => n.OnGrab(It.IsAny<GrabMessage>())).Callback<GrabMessage>(m => sent = m);

            Subject.Handle(new ContentGrabbedEvent(GivenRemoteContent(1, 2, 3)));

            sent.Message.Should().Be("Game Title - Ports 1-3 [Europe]");
        }

        [Test]
        public void should_list_contents_when_grabbing_single_port()
        {
            GrabMessage sent = null;
            _notification.Setup(n => n.OnGrab(It.IsAny<GrabMessage>())).Callback<GrabMessage>(m => sent = m);

            Subject.Handle(new ContentGrabbedEvent(GivenRemoteContent(2)));

            sent.Message.Should().Be("Game Title - 2x01x02 - Content 1 + Content 2 [Europe]");
        }

        [Test]
        public void should_leave_out_the_brackets_when_the_release_names_no_criterion()
        {
            var remoteContent = GivenRemoteContent(1, 2);
            remoteContent.ParsedContentInfo.Criteria = new ReleaseCriteria();

            GivenImportCompleteMessage(remoteContent).Should().Be("Game Title - Ports 1-2");
        }

        [Test]
        public void should_show_the_ports_when_several_ports_are_imported()
        {
            GivenImportCompleteMessage(GivenRemoteContent(1, 2, 3))
                .Should().Be("Game Title - Ports 1-3 [Europe]");
        }

        [Test]
        public void should_list_ports_when_imported_ports_are_not_contiguous()
        {
            GivenImportCompleteMessage(GivenRemoteContent(1, 3))
                .Should().Be("Game Title - Ports 1, 3 [Europe]");
        }

        [TestCase(DeleteMediaFileReason.Manual, 1)]
        [TestCase(DeleteMediaFileReason.Unlinked, 0)]
        public void should_only_announce_a_file_that_was_deleted(DeleteMediaFileReason reason, int count)
        {
            var file = new ContentFile { Id = 1, GameId = 1, RelativePath = "game.iso", Game = _game, Contents = GivenRemoteContent(1).Contents };

            Mocker.GetMock<INotificationFactory>().Setup(s => s.OnContentFileDeleteEnabled(It.IsAny<bool>())).Returns([_notification.Object]);

            Subject.Handle(new ContentFileDeletedEvent(file, reason));

            _notification.Verify(n => n.OnContentFileDelete(It.IsAny<ContentFileDeleteMessage>()), Times.Exactly(count));
        }

        private List<GameDeleteMessage> GivenGameDeleteNotification()
        {
            var sent = new List<GameDeleteMessage>();

            _notification.Setup(n => n.OnGameDelete(It.IsAny<GameDeleteMessage>())).Callback<GameDeleteMessage>(sent.Add);
            Mocker.GetMock<INotificationFactory>().Setup(s => s.OnGameDeleteEnabled(It.IsAny<bool>())).Returns([_notification.Object]);

            return sent;
        }

        [Test]
        public void should_only_announce_the_elements_that_can_be_deleted_with_each_game()
        {
            var sent = GivenGameDeleteNotification();
            var another = new Game { Id = 2, Title = "Another" };
            var file = new ContentFile { Id = 1, GameId = 1, RelativePath = "game.iso" };
            var refusedFile = new ContentFile { Id = 2, GameId = 1, RelativePath = "refused.iso" };
            var anotherFile = new ContentFile { Id = 3, GameId = 2, RelativePath = "another.iso" };
            var deletedEvent = new GameDeletedEvent([_game, another], [file, refusedFile, anotherFile], true, false);

            Mocker.GetMock<IDiskElementService>().Setup(s => s.CanRemove(file, out It.Ref<string>.IsAny, deletedEvent)).Returns(true);
            Mocker.GetMock<IDiskElementService>().Setup(s => s.CanRemove(anotherFile, out It.Ref<string>.IsAny, deletedEvent)).Returns(true);

            Subject.Handle(deletedEvent);

            sent.Select(m => m.Game).Should().Equal(_game, another);
            sent[0].ContentFiles.Should().Equal(file);
            sent[0].Message.Should().Contain("game.iso").And.NotContain("refused.iso");
            sent[1].ContentFiles.Should().Equal(anotherFile);
        }

        [Test]
        public void should_announce_no_element_when_the_files_are_kept()
        {
            var sent = GivenGameDeleteNotification();

            Subject.Handle(new GameDeletedEvent([_game], [new ContentFile { Id = 1, GameId = 1, RelativePath = "game.iso" }], false, false));

            sent.Single().DeletedFiles.Should().BeFalse();
            sent.Single().ContentFiles.Should().BeEmpty();
            sent.Single().Message.Should().Contain("not deleted");
        }
    }
}
