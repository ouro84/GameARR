using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Options;
using NzbDrone.Host;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Calendar;
using Sonarr.Http.Extensions;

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

        [TestCase("scripts/docs.sh", "src/NzbDrone.Console/SwaggerHostFactory.cs", "OPENAPI_DATA_FOLDER")]
        [TestCase("scripts/test.sh", "src/NzbDrone.Test.Common/LoggingTest.cs", "TESTS_LOG_OUTPUT")]
        [TestCase("src/Sonarr.Http/Middleware/ViteDevMiddleware.cs", "src/Sonarr.Http/Frontend/ViteDevServer.cs", "VITE_DEV_SERVER")]
        [TestCase("distribution/windows/setup/build.bat", "distribution/windows/setup/gamearr.iss", "VERSION")]
        [TestCase("distribution/windows/setup/build.bat", "distribution/windows/setup/gamearr.iss", "MAJOR_VERSION")]
        public void should_name_a_variable_the_same_way_on_both_sides(string writer, string reader, string suffix)
        {
            var name = new Regex($@"\b[A-Z]+_{suffix}\b");
            var written = name.Matches(Read(writer)).Select(m => m.Value).Distinct().ToList();

            written.Should().Equal($"GAMEARR_{suffix}");
            name.Matches(Read(reader)).Select(m => m.Value).Distinct().Should().Equal(written);
        }

        // A script of the user reads these variables: nothing compiles against their names
        [TestCase("src/NzbDrone.Core/Notifications/CustomScript/CustomScript.cs")]
        [TestCase("src/NzbDrone.Core/MediaFiles/ScriptImportDecider.cs")]
        public void should_prefix_every_variable_of_a_script_with_the_name_of_gamearr(string file)
        {
            var names = Regex.Matches(Read(file), @"environmentVariables\.Add\(""(?<name>[^""]+)""")
                .Select(m => m.Groups["name"].Value)
                .ToList();

            names.Should().NotBeEmpty();
            names.Should().OnlyContain(name => name.StartsWith("GameARR_"));
        }

        [Test]
        public void should_read_the_source_that_the_interface_sends()
        {
            var headers = FrontendFiles()
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"'(?<name>X-\w+-Client)':\s*'(?<source>\w+)'"))
                .Select(m => (Name: m.Groups["name"].Value, Source: m.Groups["source"].Value))
                .ToList();

            headers.Should().NotBeEmpty();

            foreach (var (name, source) in headers)
            {
                var request = new DefaultHttpContext().Request;
                request.Headers[name] = source;

                request.GetSource().Should().Be("GameARR", "the interface sends {0}: {1}", name, source);
            }
        }

        [Test]
        public void should_name_the_object_of_the_window_the_same_way_everywhere()
        {
            var declared = Regex.Match(Read("frontend/typings/Globals.d.ts"), @"interface Window \{\s*(?<name>\w+): \{").Groups["name"].Value;

            declared.Should().Be("GameARR");
            Read("index.html").Should().Contain($"window.{declared} = {{");

            var used = FrontendFiles()
                .Append(PathOf("index.html"))
                .Append(PathOf("src/NzbDrone.Automation.Test/AutomationTest.cs"))
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"\bwindow\.(?<name>(?:Sonarr|GameARR)\w*)"))
                .Select(m => m.Groups["name"].Value)
                .Distinct();

            used.Should().BeEquivalentTo(declared, $"{declared}Api");
        }

        [Test]
        public void should_link_to_the_address_of_the_calendar_feed()
        {
            var route = typeof(CalendarFeedController)
                .GetMethod(nameof(CalendarFeedController.GetCalendarFeed))!
                .GetCustomAttribute<HttpGetAttribute>()!
                .Template;

            route.Should().Be("gamearr.ics");
            Read("frontend/src/Calendar/iCal/CalendarLinkModalContent.tsx").Should().Contain($"/feed/v5/calendar/{route}?");
        }

        // The interface has the name in one constant, and the pages that are not built from it write it
        [TestCase("frontend/src/Utilities/appName.ts", "APP_NAME = '(?<name>[^']*)'")]
        [TestCase("index.html", "<title>(?<name>[^<]*)</title>")]
        [TestCase("frontend/src/login.html", "<title>Login - (?<name>[^<]*)</title>")]
        [TestCase("frontend/src/logout.html", "<title>Signed Out - (?<name>[^<]*)</title>")]
        public void should_give_the_application_the_same_name_in_the_interface(string file, string pattern)
        {
            Regex.Match(Read(file), pattern).Groups["name"].Value.Should().Be(BuildInfo.AppName);
        }

        [TestCase("index.html")]
        [TestCase("frontend/src/login.html")]
        [TestCase("frontend/src/logout.html")]
        public void should_only_name_sonarr_on_a_page_in_the_copyright_notice(string file)
        {
            // The notice stays the one of Sonarr: the license asks to keep it
            Regex.Replace(Read(file), @"<span>&copy;</span>\s*<span id=""year""></span>\s*<span>-</span>\s*<span>Sonarr</span>", string.Empty)
                 .Should()
                 .NotContainEquivalentOf("sonarr");
        }

        [TestCase("src/NzbDrone.Core/Localization/Core/en.json")]
        [TestCase("src/NzbDrone.Core/Localization/Core/fr.json")]
        public void should_not_name_sonarr_in_a_text_outside_the_credits_and_links(string file)
        {
            // The channel of Sonarr, until GameARR has its own links
            var creditsAndLinks = new[] { "IRCLinkText" };

            var texts = JsonSerializer.Deserialize<Dictionary<string, string>>(Read(file));

            texts.Where(t => t.Value.Contains("sonarr", StringComparison.OrdinalIgnoreCase))
                .Select(t => t.Key)
                .Should()
                .BeSubsetOf(creditsAndLinks);
        }

        [Test]
        public void should_have_the_same_translation_keys_in_both_languages()
        {
            Translations("fr").Keys.Should().BeEquivalentTo(Translations("en").Keys);
        }

        [Test]
        public void should_have_the_same_variables_in_both_languages()
        {
            var english = Translations("en");
            var french = Translations("fr");

            var different = english.Keys
                .Intersect(french.Keys)
                .Where(key => !Variables(english[key]).SetEquals(Variables(french[key])));

            string.Join(", ", different).Should().BeEmpty();
        }

        // A caller writes the key between quotes: a key that is built from pieces needs an entry here, with its reason
        [Test]
        public void should_call_every_translation_key()
        {
            var calledWithoutItsName = Array.Empty<string>();

            var literals = SourceFiles()
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"([""'`])(?<key>\w+)\1"))
                .Select(m => m.Groups["key"].Value)
                .ToHashSet();

            var uncalled = Translations("en").Keys
                .Where(key => !literals.Contains(key))
                .Except(calledWithoutItsName);

            string.Join(", ", uncalled).Should().BeEmpty();
        }

        private AuthOptions GetAuthOptions()
        {
            var context = new StartupContext($"/{StartupContext.APPDATA}={TempFolder}");
            var services = new ServiceCollection();

            Bootstrap.ConfigureOptions(services, Bootstrap.GetConfiguration(context));

            using var provider = services.BuildServiceProvider();

            return provider.GetRequiredService<IOptions<AuthOptions>>().Value;
        }

        private static IEnumerable<string> FrontendFiles()
        {
            var extensions = new[] { ".js", ".ts", ".tsx" };

            return Directory.EnumerateFiles(PathOf("frontend/src"), "*", SearchOption.AllDirectories)
                .Where(file => extensions.Contains(Path.GetExtension(file)));
        }

        private static IEnumerable<string> SourceFiles()
        {
            var extensions = new[] { ".cs", ".js", ".ts", ".tsx" };

            return Directory.EnumerateFiles(PathOf("src"), "*", SearchOption.AllDirectories)
                .Where(file => !Path.GetRelativePath(PathOf("src"), file).Split(Path.DirectorySeparatorChar)[0].Contains(".Test"))
                .Concat(FrontendFiles().Where(file => !file.Contains(".test.")))
                .Where(file => extensions.Contains(Path.GetExtension(file)));
        }

        private static Dictionary<string, string> Translations(string language)
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(Read($"src/NzbDrone.Core/Localization/Core/{language}.json"));
        }

        private static HashSet<string> Variables(string text)
        {
            return Regex.Matches(text, @"\{[a-z0-9]+\}", RegexOptions.IgnoreCase).Select(m => m.Value).ToHashSet();
        }

        private static string Read(string file)
        {
            return File.ReadAllText(PathOf(file));
        }

        private static string PathOf(string file)
        {
            var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (!File.Exists(Path.Combine(folder.FullName, "global.json")))
            {
                folder = folder.Parent ?? throw new InvalidOperationException("The tests do not run from the repository");
            }

            return Path.Combine(folder.FullName, file);
        }
    }
}
