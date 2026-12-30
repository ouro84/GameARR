using System;
using System.Linq;
using System.Net;
using System.Text;
using FluentAssertions;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Igdb
{
    [TestFixture]
    public class IgdbProxyFixture : IgdbTest<IgdbProxy>
    {
        private const string Query = "fields name; where id = (1802);";

        private static string FormOf(HttpRequest request)
        {
            return Encoding.UTF8.GetString(request.ContentData);
        }

        private static (HttpStatusCode Status, string Content)? Refused()
        {
            return (HttpStatusCode.Unauthorized, "{\"message\":\"Authorization Failure\"}");
        }

        [Test]
        public void should_ask_twitch_for_a_token_and_send_it_to_igdb()
        {
            Subject.GetGames(Query).Should().BeEmpty();

            FormOf(Igdb.TokenRequests.Single()).Should().Be($"client_id={ClientId}&client_secret={ClientSecret}&grant_type=client_credentials");

            var request = Igdb.GameRequests.Single();
            request.Headers.GetSingleValue("Client-ID").Should().Be(ClientId);
            request.Headers.GetSingleValue("Authorization").Should().Be("Bearer " + FakeIgdb.TokenNumber(1));
            Igdb.Queries.Single().Should().Be(Query);
        }

        [Test]
        public void should_reuse_the_token()
        {
            Subject.GetGames(Query);
            Subject.GetGames(Query);

            Igdb.TokenRequests.Should().HaveCount(1);
            Igdb.GameRequests.Should().HaveCount(2);
        }

        [Test]
        public void should_renew_a_token_about_to_expire()
        {
            Igdb.TokenAnswer = count => (HttpStatusCode.OK, $"{{\"access_token\":\"{FakeIgdb.TokenNumber(count)}\",\"expires_in\":60}}");

            Subject.GetGames(Query);
            Subject.GetGames(Query);

            Igdb.GameRequests.Select(r => r.Headers.GetSingleValue("Authorization"))
                .Should()
                .Equal("Bearer " + FakeIgdb.TokenNumber(1), "Bearer " + FakeIgdb.TokenNumber(2));
        }

        [Test]
        public void should_renew_the_token_when_the_keys_change()
        {
            Subject.GetGames(Query);
            GivenSettings("otherid", "othersecret");
            Subject.GetGames(Query);

            Igdb.TokenRequests.Should().HaveCount(2);
            FormOf(Igdb.TokenRequests.Last()).Should().Contain("othersecret");
        }

        [Test]
        public void should_renew_the_token_once_when_igdb_refuses_it()
        {
            Igdb.GameAnswer = count => count == 1 ? Refused() : null;

            Subject.GetGames(Query).Should().BeEmpty();

            Igdb.TokenRequests.Should().HaveCount(2);
            Igdb.GameRequests.Last().Headers.GetSingleValue("Authorization").Should().Be("Bearer " + FakeIgdb.TokenNumber(2));
        }

        [Test]
        public void should_fail_when_igdb_refuses_two_tokens_in_a_row()
        {
            Igdb.GameAnswer = _ => Refused();

            Subject.Invoking(s => s.GetGames(Query)).Should().Throw<IgdbException>().WithMessage("*401*");

            Igdb.TokenRequests.Should().HaveCount(2);
            Igdb.GameRequests.Should().HaveCount(2);
        }

        [TestCase(HttpStatusCode.BadRequest)]
        [TestCase(HttpStatusCode.Forbidden)]
        public void should_say_that_twitch_refused_the_keys(HttpStatusCode status)
        {
            Igdb.TokenAnswer = _ => (status, "{\"status\":403,\"message\":\"invalid client secret\"}");

            Subject.Invoking(s => s.GetGames(Query)).Should().Throw<IgdbException>().WithMessage("Twitch refused the IGDB keys*");

            Igdb.GameRequests.Should().BeEmpty();
        }

        [TestCase(HttpStatusCode.InternalServerError)]
        [TestCase(HttpStatusCode.TooManyRequests)]
        public void should_not_blame_the_keys_when_twitch_is_unavailable(HttpStatusCode status)
        {
            Igdb.TokenAnswer = _ => (status, "{}");

            Subject.Invoking(s => s.GetGames(Query)).Should().Throw<IgdbException>().Which.Message.Should().NotContain("refused");
        }

        [TestCase(null, null)]
        [TestCase("", "")]
        [TestCase(ClientId, "")]
        [TestCase("", ClientSecret)]
        public void should_say_that_a_key_is_missing(string clientId, string clientSecret)
        {
            GivenSettings(clientId, clientSecret);
            Mocker.GetMock<ILocalizationService>().Setup(s => s.GetLocalizedString("IgdbKeysMissing")).Returns("IgdbKeysMissing");

            Subject.Invoking(s => s.GetGames(Query)).Should().Throw<IgdbException>().WithMessage("IgdbKeysMissing");

            Igdb.TokenRequests.Should().BeEmpty();
            Igdb.GameRequests.Should().BeEmpty();
        }

        [Test]
        public void should_prefer_the_environment_variables_to_the_settings()
        {
            Environment.ClientId = "environmentid";
            Environment.ClientSecret = "environmentsecret";

            Subject.GetGames(Query);

            FormOf(Igdb.TokenRequests.Single()).Should().Contain("client_id=environmentid&client_secret=environmentsecret");
        }

        [Test]
        public void should_ignore_empty_environment_variables()
        {
            Environment.ClientId = "";
            Environment.ClientSecret = "";

            Subject.GetGames(Query);

            FormOf(Igdb.TokenRequests.Single()).Should().Contain($"client_id={ClientId}&client_secret={ClientSecret}");
        }

        [Test]
        public void should_limit_igdb_to_four_requests_per_second()
        {
            Subject.GetGames(Query);
            Subject.GetGames(Query);

            Mocker.GetMock<IRateLimitService>()
                  .Verify(s => s.WaitAndPulseAsync("api.igdb.com", null, TimeSpan.FromMilliseconds(250)), Times.Exactly(2));
        }

        [Test]
        public void should_let_http_client_handle_too_many_requests()
        {
            Igdb.GameAnswer = _ => (HttpStatusCode.TooManyRequests, "{}");

            Subject.Invoking(s => s.GetGames(Query)).Should().Throw<TooManyRequestsException>();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_say_that_igdb_is_unavailable()
        {
            Igdb.GameAnswer = _ => (HttpStatusCode.InternalServerError, "{}");

            Subject.Invoking(s => s.GetGames(Query)).Should().Throw<IgdbException>().WithMessage("Unable to communicate with IGDB*");

            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(HttpStatusCode.OK, "{\"access_token\":\"accesstoken1\",\"expires_in\":5184000}", false)]
        [TestCase(HttpStatusCode.OK, "{\"access_token\":\"accesstoken1\",\"expires_in\":5184000}", true)]
        [TestCase(HttpStatusCode.OK, "{\"access_token\":\"accesstoken1\"oops", false)]
        [TestCase(HttpStatusCode.OK, "{\"access_token\":\"accesstoken1\",\"expires_in\":\"accesstoken1\"}", false)]
        [TestCase(HttpStatusCode.OK, "{}", false)]
        [TestCase(HttpStatusCode.Forbidden, "{\"message\":\"invalid client secret\"}", false)]
        [TestCase(HttpStatusCode.InternalServerError, "{}", false)]
        public void should_not_log_nor_throw_the_secret_and_the_token(HttpStatusCode tokenStatus, string tokenContent, bool refusedByIgdb)
        {
            Igdb.TokenAnswer = _ => (tokenStatus, tokenContent);
            Igdb.GameAnswer = _ => refusedByIgdb ? Refused() : null;

            // Before CleanseLogMessage: the secrets must not even reach it.
            var target = new MemoryTarget { Layout = "${message} ${exception:format=ToString}" };
            var rule = new LoggingRule("*", LogLevel.Trace, target);
            LogManager.Configuration.LoggingRules.Add(rule);
            LogManager.ReconfigExistingLoggers();

            var output = "";

            try
            {
                Subject.GetGames(Query);
            }
            catch (IgdbException ex)
            {
                output = ex.ToString();
            }
            finally
            {
                LogManager.Configuration.LoggingRules.Remove(rule);
                LogManager.ReconfigExistingLoggers();
            }

            target.Logs.Should().Contain(l => l.Contains(FakeIgdb.TokenUrl));

            output += string.Join("\n", target.Logs);
            output.Should().NotContain(ClientSecret);
            output.Should().NotContain("accesstoken");
        }
    }
}
