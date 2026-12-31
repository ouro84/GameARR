using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Xml.Linq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using RestSharp;

namespace NzbDrone.Test.Common
{
    public class NzbDroneRunner
    {
        private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(2);

        private readonly IProcessProvider _processProvider;
        private readonly IRestClient _restClient;
        private Process _nzbDroneProcess;
        private bool _enableAuth;

        public string AppData { get; private set; }
        public string ApiKey { get; private set; }
        public int Port { get; private set; }

        public NzbDroneRunner(Logger logger, int port = 8989)
        {
            _processProvider = new ProcessProvider(logger);
            _restClient = new RestClient($"http://localhost:{port}/api/v5");

            Port = port;
        }

        public void Start(bool enableAuth = false, IReadOnlyDictionary<string, string> environment = null)
        {
            _enableAuth = enableAuth;
            AppData = Path.Combine(TestContext.CurrentContext.TestDirectory, "_intg_" + TestBase.GetUID());
            Directory.CreateDirectory(AppData);

            GenerateConfigFile(enableAuth);

            Start(Path.Combine(GetApplicationFolder(), ConsoleExe), environment);

            var startTime = Stopwatch.StartNew();

            while (true)
            {
                _nzbDroneProcess.Refresh();

                if (_nzbDroneProcess.HasExited)
                {
                    Assert.Fail("Process has exited");
                }

                var request = new RestRequest("system/status");
                request.AddHeader("Authorization", ApiKey);
                request.AddHeader("X-Api-Key", ApiKey);

                var statusCall = _restClient.Get(request);

                if (statusCall.ResponseStatus == ResponseStatus.Completed)
                {
                    TestContext.Progress.WriteLine($"Sonarr {Port} is started. Running Tests");
                    return;
                }

                if (startTime.Elapsed > StartTimeout)
                {
                    Assert.Fail($"Sonarr did not answer within {StartTimeout.TotalSeconds} seconds");
                }

                TestContext.Progress.WriteLine("Waiting for Sonarr to start. Response Status : {0}  [{1}] {2}", statusCall.ResponseStatus, statusCall.StatusDescription, statusCall.ErrorException.Message);

                Thread.Sleep(500);
            }
        }

        public void Kill()
        {
            try
            {
                if (_nzbDroneProcess != null)
                {
                    _nzbDroneProcess.Refresh();
                    if (_nzbDroneProcess.HasExited)
                    {
                        var log = File.ReadAllLines(Path.Combine(AppData, "logs", "Sonarr.trace.txt"));
                        var output = log.Join(Environment.NewLine);
                        TestContext.Progress.WriteLine("Process has exited prematurely: ExitCode={0} Output:\n{1}", _nzbDroneProcess.ExitCode, output);
                    }

                    _processProvider.Kill(_nzbDroneProcess.Id);
                }
            }
            catch (InvalidOperationException)
            {
                // May happen if the process closes while being closed
            }

            TestBase.DeleteTempFolder(AppData);
        }

        public void KillAll()
        {
            try
            {
                if (_nzbDroneProcess != null)
                {
                    _processProvider.Kill(_nzbDroneProcess.Id);
                }

                _processProvider.KillAll(ProcessProvider.SONARR_CONSOLE_PROCESS_NAME);
                _processProvider.KillAll(ProcessProvider.SONARR_PROCESS_NAME);
            }
            catch (InvalidOperationException)
            {
                // May happen if the process closes while being closed
            }

            TestBase.DeleteTempFolder(AppData);
        }

        private static string ConsoleExe => OsInfo.IsWindows ? "Sonarr.Console.exe" : "Sonarr";

        // A package of the tests has the application in bin. After a build, it is in _output, at
        // the place the tests have in _tests: net10.0, or net10.0/<runtime>/publish.
        private static string GetApplicationFolder()
        {
            var testFolder = TestContext.CurrentContext.TestDirectory;
            var packageFolder = Path.Combine(testFolder, "bin");

            if (File.Exists(Path.Combine(packageFolder, ConsoleExe)))
            {
                return packageFolder;
            }

            var testRoot = new DirectoryInfo(testFolder);

            while (testRoot != null && testRoot.Name != "_tests")
            {
                testRoot = testRoot.Parent;
            }

            if (testRoot?.Parent == null)
            {
                throw new DirectoryNotFoundException($"No application to test, neither in {packageFolder} nor in the _output folder of a build");
            }

            return Path.Combine(testRoot.Parent.FullName, "_output", Path.GetRelativePath(testRoot.FullName, testFolder));
        }

        private void Start(string outputSonarrConsoleExe, IReadOnlyDictionary<string, string> environment)
        {
            StringDictionary envVars = new();

            foreach (var (name, value) in environment ?? new Dictionary<string, string>())
            {
                envVars.Add(name, value);
            }

            if (!_enableAuth)
            {
                envVars.Add("Sonarr__Auth__Method", "None");
            }

            TestContext.Progress.WriteLine("Starting instance from {0} on port {1}", outputSonarrConsoleExe, Port);

            var args = "-nobrowser -nosingleinstancecheck -data=\"" + AppData + "\"";
            _nzbDroneProcess = _processProvider.Start(outputSonarrConsoleExe, args, envVars, OnOutputDataReceived, OnOutputDataReceived);
        }

        private void OnOutputDataReceived(string data)
        {
            TestContext.Progress.WriteLine($" [{Port}] > " + data);

            if (data.Contains("Press enter to exit"))
            {
                _nzbDroneProcess.StandardInput.WriteLine(" ");
            }
        }

        private void GenerateConfigFile(bool enableAuth)
        {
            var configFile = Path.Combine(AppData, "config.xml");

            // Generate and set the api key so we don't have to poll the config file
            var apiKey = Guid.NewGuid().ToString().Replace("-", "");

            var xDoc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement(ConfigFileProvider.CONFIG_ELEMENT_NAME,
                             new XElement(nameof(ConfigFileProvider.ApiKey), apiKey),
                             new XElement(nameof(ConfigFileProvider.LogLevel), "trace"),
                             new XElement(nameof(ConfigFileProvider.AnalyticsEnabled), false),
                             new XElement(nameof(ConfigFileProvider.AuthenticationMethod), enableAuth ? "Forms" : "None"),
                             new XElement(nameof(ConfigFileProvider.AuthenticationRequired), "DisabledForLocalAddresses"),
                             new XElement(nameof(ConfigFileProvider.AllowedHosts), "localhost"),
                             new XElement(nameof(ConfigFileProvider.Port), Port)));

            var data = xDoc.ToString();

            File.WriteAllText(configFile, data);

            ApiKey = apiKey;
        }

        public static void EnsureUiContent()
        {
            // Writes a dummy CSS file for testing static resources, since neither debug nor
            // release builds ship one as part of running the integration tests. Called once
            // per test assembly via a SetUpFixture so parallel fixtures don't race on the
            // shared file.

            var contentDirectory = BuildInfo.IsDebug
                ? Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "_output", "UI", "Content")
                : Path.Combine(GetApplicationFolder(), "UI", "Content");
            var stylesPath = Path.Combine(contentDirectory, "styles.css");

            Directory.CreateDirectory(contentDirectory);

            if (!File.Exists(stylesPath))
            {
                File.WriteAllText(stylesPath, ".test { display: flex; }");
            }
        }
    }
}
