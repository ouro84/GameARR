using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Discord;
using NzbDrone.Core.Notifications.Discord.Payloads;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.NotificationTests.DiscordTests
{
    [TestFixture]
    public class DiscordFixture : CoreTest<Discord>
    {
        private DiscordPayload _payload;

        [SetUp]
        public void Setup()
        {
            Subject.Definition = new NotificationDefinition
            {
                Settings = new DiscordSettings
                {
                    GrabFields = [(int)DiscordGrabFieldType.Criteria],
                    ImportFields = [(int)DiscordImportFieldType.Criteria]
                }
            };

            Mocker.GetMock<IDiscordProxy>()
                  .Setup(s => s.SendPayload(It.IsAny<DiscordPayload>(), It.IsAny<DiscordSettings>()))
                  .Callback<DiscordPayload, DiscordSettings>((payload, _) => _payload = payload);
        }

        private void Grab(ReleaseCriteria criteria)
        {
            Subject.OnGrab(new GrabMessage
            {
                Game = new Game { Title = "Game Title" },
                RemoteContent = new RemoteContent
                {
                    ParsedContentInfo = new ParsedContentInfo { Criteria = criteria },
                    Contents = [new Content { PlatformId = 1, ContentNumber = 1, Title = "Content Title" }]
                }
            });
        }

        [Test]
        public void should_show_the_criteria_of_a_grabbed_release()
        {
            Grab(new ReleaseCriteria { Regions = [Region.Europe], Formats = ["ISO"] });

            var field = _payload.Embeds.Single().Fields.Single();

            field.Name.Should().Be("Criteria");
            field.Value.Should().Be("Europe, ISO");
        }

        [Test]
        public void should_leave_out_the_field_when_the_release_names_no_criterion()
        {
            Grab(new ReleaseCriteria());

            _payload.Embeds.Single().Fields.Should().BeEmpty();
        }

        [Test]
        public void should_leave_out_the_field_when_the_release_of_a_file_is_unknown()
        {
            Subject.OnDownload(new DownloadMessage
            {
                Game = new Game { Title = "Game Title" },
                ContentFile = new ContentFile
                {
                    Contents = new List<Content> { new() { PlatformId = 1, ContentNumber = 1, Title = "Content Title" } }
                },
                OldFiles = []
            });

            _payload.Embeds.Single().Fields.Should().BeEmpty();
        }
    }
}
