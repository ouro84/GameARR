using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Webhook;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationRepositoryFixture : DbTest<NotificationRepository, NotificationDefinition>
    {
        [Test]
        public void should_store_game_and_content_file_events()
        {
            Subject.Insert(new NotificationDefinition
            {
                Name = "Webhook",
                Implementation = "Webhook",
                Settings = new WebhookSettings(),
                OnGameAdd = true,
                OnGameDelete = true,
                OnContentFileDelete = true,
                OnContentFileDeleteForUpgrade = true
            });

            var stored = Subject.Single();

            stored.OnGameAdd.Should().BeTrue();
            stored.OnGameDelete.Should().BeTrue();
            stored.OnContentFileDelete.Should().BeTrue();
            stored.OnContentFileDeleteForUpgrade.Should().BeTrue();
        }
    }
}
