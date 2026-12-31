using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Common.Options;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class ProxyCheckFixture : CoreTest<ProxyCheck>
    {
        private const string TokenUrl = "https://id.twitch.tv/oauth2/token";

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant(Options.Create(new IgdbOptions { TokenUrl = TokenUrl }));

            Mocker.GetMock<IConfigService>().SetupGet(c => c.ProxyEnabled).Returns(true);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ProxyHostname).Returns("localhost");
        }

        private void GivenAnswer(HttpStatusCode statusCode)
        {
            Mocker.GetMock<IHttpClient>()
                .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), string.Empty, statusCode));
        }

        [Test]
        public void should_not_send_a_request_when_the_proxy_is_disabled()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ProxyEnabled).Returns(false);

            Subject.Check().ShouldBeOk();

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Never());
        }

        [TestCase(HttpStatusCode.OK)]
        [TestCase(HttpStatusCode.BadRequest)]
        [TestCase(HttpStatusCode.NotFound)]
        public void should_be_ok_whatever_twitch_answers(HttpStatusCode statusCode)
        {
            GivenAnswer(statusCode);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_ask_the_token_url_without_keys_and_accept_an_error()
        {
            GivenAnswer(HttpStatusCode.BadRequest);

            Subject.Check();

            Mocker.GetMock<IHttpClient>()
                .Verify(c => c.Execute(It.Is<HttpRequest>(r => r.Url.FullUri == TokenUrl && r.SuppressHttpError && r.ContentData == null)), Times.Once());
        }

        [Test]
        public void should_return_error_when_the_request_fails()
        {
            Mocker.GetMock<IHttpClient>()
                .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                .Throws(new WebException("The proxy tunnel request failed with status code '400'."));

            var result = Subject.Check();

            result.ShouldBeError();
            result.Reason.Should().Be(HealthCheckReason.ProxyFailed);

            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
