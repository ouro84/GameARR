using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Reflection;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class IgdbKeysCheckFixture : CoreTest<IgdbKeysCheck>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                  .Returns("Some Error Message");
        }

        private void GivenKeys(string clientId, string clientSecret)
        {
            Mocker.GetMock<IIgdbKeysProvider>()
                  .Setup(s => s.GetKeys())
                  .Returns(new IgdbKeys(clientId, clientSecret));
        }

        [Test]
        public void should_return_ok_when_both_keys_are_set()
        {
            GivenKeys("id", "secret");

            Subject.Check().ShouldBeOk();
        }

        [TestCase("", "")]
        [TestCase("id", "")]
        [TestCase("", "secret")]
        public void should_return_error_when_a_key_is_missing(string clientId, string clientSecret)
        {
            GivenKeys(clientId, clientSecret);

            var result = Subject.Check();

            result.ShouldBeError();
            result.Reason.Should().Be(HealthCheckReason.IgdbKeysMissing);
        }

        [Test]
        public void should_run_at_startup_and_after_a_settings_change()
        {
            Subject.CheckOnStartup.Should().BeTrue();
            typeof(IgdbKeysCheck).GetAttributes<CheckOnAttribute>().Single().EventType.Should().Be(typeof(ConfigSavedEvent));
        }
    }
}
