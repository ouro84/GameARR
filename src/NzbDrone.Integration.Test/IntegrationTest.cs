using System.Threading;
using FluentAssertions;
using NLog;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Integration.Test.Fakes;
using NzbDrone.Test.Common;
using RestSharp;

namespace NzbDrone.Integration.Test
{
    public abstract class IntegrationTest : IntegrationTestBase
    {
        protected static int StaticPort = ConfigFileProvider.DEFAULT_PORT;

        protected NzbDroneRunner _runner;

        protected FakeServices Services { get; private set; }

        protected int Port { get; private set; }

        protected override string RootUrl => $"http://localhost:{Port}/";

        protected override string ApiKey => _runner.ApiKey;

        protected override void StartTestTarget()
        {
            Port = Interlocked.Increment(ref StaticPort);

            Services = new FakeServices();

            _runner = new NzbDroneRunner(LogManager.GetCurrentClassLogger(), Port);
            _runner.Start(environment: Services.Environment);
        }

        protected override void InitializeTestTarget()
        {
            // Make sure scheduled tasks have been initialized before running any test
            WaitForCompletion(() => RestClient.Execute(new RestRequest("system/task")).Content?.Contains("RssSync") == true);
        }

        protected override void StopTestTarget()
        {
            _runner?.Kill();
            Services?.Dispose();
        }

        // Not in the teardown of the fixture: a failure there fails no test
        [TearDown]
        public void ShouldOnlySendExpectedRequests()
        {
            Services.UnexpectedRequests.Should().BeEmpty();
        }
    }
}
