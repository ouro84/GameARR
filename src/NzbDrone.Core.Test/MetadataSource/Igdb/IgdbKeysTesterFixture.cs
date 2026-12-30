using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Igdb
{
    [TestFixture]
    public class IgdbKeysTesterFixture : IgdbTest<IgdbKeysTester>
    {
        private static readonly IgdbKeys Keys = new(ClientId, ClientSecret);

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                  .Returns<string>(key => key);
        }

        private void ShouldFail(string propertyName, string message)
        {
            var failure = Subject.Test(Keys).Errors.Single();

            failure.PropertyName.Should().Be(propertyName);
            failure.ErrorMessage.Should().Be(message);
            failure.AttemptedValue.Should().BeNull();
        }

        [Test]
        public void should_accept_keys_that_get_a_token()
        {
            Subject.Test(Keys).IsValid.Should().BeTrue();

            Igdb.TokenRequests.Should().HaveCount(1);
        }

        [TestCase(null, ClientSecret, "IgdbClientId", "IgdbValidationClientIdRequired")]
        [TestCase(ClientId, " ", "IgdbClientSecret", "IgdbValidationClientSecretRequired")]
        public void should_name_the_missing_key(string clientId, string clientSecret, string propertyName, string message)
        {
            var failure = Subject.Test(new IgdbKeys(clientId, clientSecret)).Errors.Single();

            failure.PropertyName.Should().Be(propertyName);
            failure.ErrorMessage.Should().Be(message);
            Igdb.TokenRequests.Should().BeEmpty();
        }

        [Test]
        public void should_blame_the_client_id()
        {
            Igdb.TokenAnswer = _ => (HttpStatusCode.BadRequest, "{\"status\":400,\"message\":\"invalid client\"}");

            ShouldFail("IgdbClientId", "IgdbValidationClientIdRefused");
        }

        [Test]
        public void should_blame_the_client_secret()
        {
            Igdb.TokenAnswer = _ => (HttpStatusCode.Forbidden, "{\"status\":403,\"message\":\"invalid client secret\"}");

            ShouldFail("IgdbClientSecret", "IgdbValidationClientSecretRefused");
        }

        [Test]
        public void should_not_choose_a_key_when_twitch_does_not()
        {
            Igdb.TokenAnswer = _ => (HttpStatusCode.Unauthorized, "{}");

            ShouldFail("", "IgdbValidationKeysRefused");
        }

        [TestCase(HttpStatusCode.InternalServerError, "{}")]
        [TestCase(HttpStatusCode.TooManyRequests, "{}")]
        [TestCase(HttpStatusCode.OK, "<html>")]
        public void should_not_blame_the_keys_when_twitch_does_not_answer(HttpStatusCode status, string content)
        {
            Igdb.TokenAnswer = _ => (status, content);

            ShouldFail("", "IgdbValidationTwitchUnreachable");

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_say_that_twitch_is_unreachable()
        {
            Igdb.TokenAnswer = _ => throw new WebException("No such host is known.");

            ShouldFail("", "IgdbValidationTwitchUnreachable");

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_leave_the_token_in_use_alone()
        {
            var provider = Mocker.Resolve<IIgdbTokenProvider>();
            var token = provider.GetToken(Keys);

            Subject.Test(new IgdbKeys("otherid", "othersecret"));

            provider.GetToken(Keys).Should().Be(token);
            Igdb.TokenRequests.Should().HaveCount(2);
        }
    }
}
