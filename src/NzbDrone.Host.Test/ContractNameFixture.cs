using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Options;
using NzbDrone.Host;
using NzbDrone.Test.Common;

namespace NzbDrone.App.Test
{
    // The names that GameARR shares with what it does not compile: each test fails when only one side is renamed
    [TestFixture]
    public class ContractNameFixture : TestBase
    {
        [TestCase("frontend/src/login.html")]
        [TestCase("src/Sonarr.Http/Authentication/AuthenticationService.cs")]
        [TestCase("src/NzbDrone.Core/Localization/Core/en.json")]
        [TestCase("src/NzbDrone.Core/Localization/Core/fr.json")]
        public void should_name_the_variable_that_resets_the_password(string file)
        {
            var names = Regex.Matches(Read(file), @"\b[A-Z]+__AUTH__RESETTOKEN\b").Select(m => m.Value).ToList();

            names.Should().NotBeEmpty();

            foreach (var name in names)
            {
                var previousValue = Environment.GetEnvironmentVariable(name);

                try
                {
                    Environment.SetEnvironmentVariable(name, "token");

                    GetAuthOptions().ResetToken.Should().Be("token", "{0} names {1}", file, name);
                }
                finally
                {
                    Environment.SetEnvironmentVariable(name, previousValue);
                }
            }
        }

        private AuthOptions GetAuthOptions()
        {
            var context = new StartupContext($"/{StartupContext.APPDATA}={TempFolder}");
            var services = new ServiceCollection();

            Bootstrap.ConfigureOptions(services, Bootstrap.GetConfiguration(context));

            using var provider = services.BuildServiceProvider();

            return provider.GetRequiredService<IOptions<AuthOptions>>().Value;
        }

        private static string Read(string file)
        {
            var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (!File.Exists(Path.Combine(folder.FullName, "global.json")))
            {
                folder = folder.Parent ?? throw new InvalidOperationException("The tests do not run from the repository");
            }

            return File.ReadAllText(Path.Combine(folder.FullName, file));
        }
    }
}
