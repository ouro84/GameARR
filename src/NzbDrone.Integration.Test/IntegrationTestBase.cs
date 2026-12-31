using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Processes;
using NzbDrone.Integration.Test.Client;
using NzbDrone.SignalR;
using NzbDrone.Test.Common.Categories;
using RestSharp;
using Sonarr.Api.V5.ContentFiles;
using Sonarr.Api.V5.Contents;
using Sonarr.Api.V5.DownloadClient;
using Sonarr.Api.V5.Indexers;
using Sonarr.Api.V5.Queue;
using Sonarr.Api.V5.RootFolders;
using Sonarr.Api.V5.Settings;

namespace NzbDrone.Integration.Test
{
    [IntegrationTest]
    public abstract class IntegrationTestBase
    {
        protected RestClient RestClient { get; private set; }

        public CommandClient Commands;
        public LogsClient Logs;
        public GameClient Games;
        public ClientBase<ContentResource> Contents;
        public ClientBase<ContentFileResource> ContentFiles;
        public ClientBase<RootFolderResource> RootFolders;
        public ClientBase<MetadataSourceSettingsResource> MetadataSourceSettings;
        public ProviderClient<IndexerResource> Indexers;
        public ProviderClient<DownloadClientResource> DownloadClients;
        public ReleaseClient Releases;
        public ClientBase<QueueResource> Queue;
        public HistoryClient History;

        private List<SignalRMessage> _signalRReceived;

        private HubConnection _signalrConnection;

        protected IEnumerable<SignalRMessage> SignalRMessages => _signalRReceived;

        public IntegrationTestBase()
        {
            new StartupContext();

            LogManager.Configuration = new LoggingConfiguration();
            var consoleTarget = new ConsoleTarget { Layout = "${level}: ${message} ${exception}" };
            LogManager.Configuration.AddTarget(consoleTarget.GetType().Name, consoleTarget);
            LogManager.Configuration.LoggingRules.Add(new LoggingRule("*", LogLevel.Trace, consoleTarget));
        }

        public string TempDirectory { get; private set; }

        protected abstract string RootUrl { get; }

        protected abstract string ApiKey { get; }

        protected abstract void StartTestTarget();

        protected abstract void InitializeTestTarget();

        protected abstract void StopTestTarget();

        [OneTimeSetUp]
        public void SmokeTestSetup()
        {
            StartTestTarget();
            InitRestClients();
            InitializeTestTarget();
        }

        protected virtual void InitRestClients()
        {
            RestClient = new RestClient(RootUrl + "api/v5/");
            RestClient.AddDefaultHeader("Authentication", ApiKey);
            RestClient.AddDefaultHeader("X-Api-Key", ApiKey);

            Commands = new CommandClient(RestClient, ApiKey);
            Logs = new LogsClient(RestClient, ApiKey);
            Games = new GameClient(RestClient, ApiKey);
            Contents = new ClientBase<ContentResource>(RestClient, ApiKey);
            ContentFiles = new ClientBase<ContentFileResource>(RestClient, ApiKey);
            RootFolders = new ClientBase<RootFolderResource>(RestClient, ApiKey);
            MetadataSourceSettings = new ClientBase<MetadataSourceSettingsResource>(RestClient, ApiKey, "settings/metadata");
            Indexers = new ProviderClient<IndexerResource>(RestClient, ApiKey);
            DownloadClients = new ProviderClient<DownloadClientResource>(RestClient, ApiKey);
            Releases = new ReleaseClient(RestClient, ApiKey);
            Queue = new ClientBase<QueueResource>(RestClient, ApiKey);
            History = new HistoryClient(RestClient, ApiKey);
        }

        [OneTimeTearDown]
        public void SmokeTestTearDown()
        {
            StopTestTarget();
        }

        [SetUp]
        public void IntegrationSetUp()
        {
            TempDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "_test_" + ProcessProvider.GetCurrentProcessId() + "_" + DateTime.UtcNow.Ticks);

            // Wait for things to get quiet, otherwise the previous test might influence the current one.
            Commands.WaitAll();
        }

        [TearDown]
        public async Task IntegrationTearDown()
        {
            if (_signalrConnection != null)
            {
                await _signalrConnection.StopAsync();

                _signalrConnection = null;
                _signalRReceived = new List<SignalRMessage>();
            }

            if (Directory.Exists(TempDirectory))
            {
                try
                {
                    Directory.Delete(TempDirectory, true);
                }
                catch (Exception ex)
                {
                    await TestContext.Progress.WriteLineAsync($"Failed to delete temp directory {TempDirectory}: {ex.Message}");
                }
            }
        }

        public string GetTempDirectory(params string[] args)
        {
            var path = Path.Combine(TempDirectory, Path.Combine(args));

            Directory.CreateDirectory(path);

            return path;
        }

        protected async Task ConnectSignalR()
        {
            _signalRReceived = new List<SignalRMessage>();
            _signalrConnection = new HubConnectionBuilder().WithUrl(RootUrl + "signalr/messages?access_token=" + ApiKey).Build();

            var cts = new CancellationTokenSource();

            _signalrConnection.Closed += async _ =>
            {
                await cts.CancelAsync();
            };

            _signalrConnection.On<SignalRMessage>("receiveMessage", (message) =>
            {
                _signalRReceived.Add(message);
            });

            var connected = false;
            var retryCount = 0;

            while (!connected)
            {
                try
                {
                    Console.WriteLine("Connecting to signalR");

                    await _signalrConnection.StartAsync(cts.Token);
                    connected = true;
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("SignalR connection attempt failed: {0}", ex.Message);

                    if (retryCount > 25)
                    {
                        Assert.Fail("Couldn't establish signalR connection");
                    }
                }

                retryCount++;
                await Task.Delay(200, cts.Token);
            }
        }

        public static void WaitForCompletion(Func<bool> predicate, int timeout = 10000, int interval = 500)
        {
            var count = timeout / interval;
            for (var i = 0; i < count; i++)
            {
                if (predicate())
                {
                    return;
                }

                Thread.Sleep(interval);
            }

            if (predicate())
            {
                return;
            }

            Assert.Fail("Timed on wait");
        }
    }
}
