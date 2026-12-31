using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Webhook;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class WebhookFixture : CoreTest<Webhook>
    {
        [Test]
        public void should_name_content_file_delete_payload_after_the_domain()
        {
            WebhookPayload payload = null;

            GivenPlatformFolders(@"C:\Games\pc".AsOsAgnostic());

            Mocker.GetMock<IWebhookProxy>()
                .Setup(s => s.SendWebhook(It.IsAny<WebhookPayload>(), It.IsAny<WebhookSettings>()))
                .Callback<WebhookPayload, WebhookSettings>((p, _) => payload = p);

            Mocker.GetMock<ITagRepository>()
                .Setup(s => s.GetTags(It.IsAny<HashSet<int>>()))
                .Returns(new List<Tag>());

            Subject.Definition = new NotificationDefinition { Settings = new WebhookSettings() };

            var game = Builder<Game>.CreateNew()
                .With(g => g.Images = new List<MediaCover.MediaCover>())
                .Build();

            var contentFile = new ContentFile
            {
                PlatformId = 1,
                RelativePath = "file.mkv",
                Criteria = new ReleaseCriteria { Regions = [Region.Europe], Formats = ["ISO"] },
                Game = game,
                Contents = new List<Content> { new() { GameId = game.Id, PlatformId = 2, ContentNumber = 3 } }
            };

            Subject.OnContentFileDelete(new ContentFileDeleteMessage { Game = game, ContentFile = contentFile });

            var json = payload.ToJson();

            json.Should().Contain("\"eventType\": \"ContentFileDelete\"")
                .And.Contain("\"game\":")
                .And.Contain("\"contents\":")
                .And.Contain("\"contentFile\":")
                .And.Contain("\"gameId\":")
                .And.Contain("\"platformId\": 2")
                .And.Contain("\"contentNumber\": 3")
                .And.Contain("\"criteria\":")
                .And.Contain("\"europe\"")
                .And.Contain("\"ISO\"")
                .And.NotContain("isEmpty");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_list_the_elements_that_leave_the_disk_with_a_game(bool deleteFiles)
        {
            WebhookPayload payload = null;

            GivenPlatformFolders(@"C:\Games\pc".AsOsAgnostic());

            Mocker.GetMock<IWebhookProxy>()
                .Setup(s => s.SendWebhook(It.IsAny<WebhookPayload>(), It.IsAny<WebhookSettings>()))
                .Callback<WebhookPayload, WebhookSettings>((p, _) => payload = p);
            Mocker.GetMock<ITagRepository>().Setup(s => s.GetTags(It.IsAny<HashSet<int>>())).Returns([]);

            Subject.Definition = new NotificationDefinition { Settings = new WebhookSettings() };

            var game = new Game { Id = 1, Title = "Hades" };
            var file = new ContentFile { Id = 7, PlatformId = 1, RelativePath = "Hades.iso", Size = 42 };

            Subject.OnGameDelete(new GameDeleteMessage(game, deleteFiles ? [file] : [], deleteFiles));

            var deletePayload = payload.Should().BeOfType<WebhookGameDeletePayload>().Subject;

            deletePayload.DeletedFiles.Should().Be(deleteFiles);
            deletePayload.ContentFiles.Select(f => f.Path).Should().Equal(deleteFiles ? [@"C:\Games\pc\Hades.iso".AsOsAgnostic()] : []);
        }
    }
}
