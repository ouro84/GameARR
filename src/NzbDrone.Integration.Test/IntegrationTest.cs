using System.Threading;
using NLog;
using NUnit.Framework;
using NzbDrone.Test.Common;
using RestSharp;

namespace NzbDrone.Integration.Test
{
    [Parallelizable(ParallelScope.Fixtures)]
    public abstract class IntegrationTest : IntegrationTestBase
    {
        protected static int StaticPort = 8989;

        protected NzbDroneRunner _runner;

        protected int Port { get; private set; }

        protected override string RootUrl => $"http://localhost:{Port}/";

        protected override string ApiKey => _runner.ApiKey;

        protected override void StartTestTarget()
        {
            Port = Interlocked.Increment(ref StaticPort);

            _runner = new NzbDroneRunner(LogManager.GetCurrentClassLogger(), Port);
            _runner.Kill();

            _runner.Start();
        }

        protected override void InitializeTestTarget()
        {
            // Make sure scheduled tasks have been initialized before running any test
            WaitForCompletion(() => RestClient.Execute(new RestRequest("system/task")).Content?.Contains("RssSync") == true);
        }

        protected override void StopTestTarget()
        {
            _runner.Kill();
        }
    }
}
