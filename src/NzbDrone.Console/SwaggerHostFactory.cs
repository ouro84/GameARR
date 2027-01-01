using System;
using Microsoft.Extensions.Hosting;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Host;

namespace NzbDrone.Console
{
    // Used only by the Swashbuckle CLI (scripts/docs.sh), which looks this
    // class up by name in the startup assembly instead of running Main. The
    // host is built but never started, and its data folder is the throwaway
    // folder created by the script, so generating openapi.json writes
    // nothing to the real data folder.
    public static class SwaggerHostFactory
    {
        public const string DATA_FOLDER_VARIABLE = "GAMEARR_OPENAPI_DATA_FOLDER";

        public static IHost CreateHost()
        {
            var dataFolder = Environment.GetEnvironmentVariable(DATA_FOLDER_VARIABLE);

            if (string.IsNullOrWhiteSpace(dataFolder))
            {
                throw new InvalidOperationException($"{DATA_FOLDER_VARIABLE} must name a throwaway data folder: run scripts/docs.sh");
            }

            var args = new[] { $"/{StartupContext.APPDATA}={dataFolder}", $"/{StartupContext.NO_BROWSER}" };

            return Bootstrap.CreateConsoleHostBuilder(args, new StartupContext(args)).Build();
        }
    }
}
