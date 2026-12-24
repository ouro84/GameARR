using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Webhook;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationFactoryFixture : DbTest<NotificationFactory, NotificationDefinition>
    {
        [Test]
        public void should_remove_stored_notification_of_removed_implementation_on_startup()
        {
            var repository = Mocker.Resolve<NotificationRepository>();

            Mocker.SetConstant<INotificationRepository>(repository);
            Mocker.SetConstant<IEnumerable<INotification>>(new List<INotification>());

            repository.Insert(new NotificationDefinition
            {
                Name = "Removed",
                Implementation = "Notifiarr",
                Settings = new WebhookSettings(),
                ConfigContract = "NotifiarrSettings"
            });

            Subject.Handle(new ApplicationStartedEvent());

            AllStoredModels.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
