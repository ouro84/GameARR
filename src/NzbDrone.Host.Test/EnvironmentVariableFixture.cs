using System;
using System.Collections.Generic;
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
    [TestFixture]
    public class EnvironmentVariableFixture : TestBase
    {
        private readonly Dictionary<string, string> _previousValues = new();

        [TearDown]
        public void RestoreVariables()
        {
            foreach (var (name, value) in _previousValues)
            {
                Environment.SetEnvironmentVariable(name, value);
            }

            _previousValues.Clear();
        }

        [Test]
        public void should_ignore_a_variable_meant_for_sonarr()
        {
            GivenVariable("SONARR__SERVER__PORT", "1234");

            GetOptions<ServerOptions>().Port.Should().BeNull();
        }

        [Test]
        public void should_read_the_server_port()
        {
            GivenVariable("SONARR__SERVER__PORT", "1234");
            GivenVariable("GAMEARR__SERVER__PORT", "2345");

            GetOptions<ServerOptions>().Port.Should().Be(2345);
        }

        [Test]
        public void should_read_the_other_sections()
        {
            GivenVariable("GAMEARR__APP__INSTANCENAME", "GameARR Test");
            GivenVariable("GAMEARR__AUTH__METHOD", "None");
            GivenVariable("GAMEARR__LOG__LEVEL", "trace");

            GetOptions<AppOptions>().InstanceName.Should().Be("GameARR Test");
            GetOptions<AuthOptions>().Method.Should().Be("None");
            GetOptions<LogOptions>().Level.Should().Be("trace");
        }

        private void GivenVariable(string name, string value)
        {
            _previousValues.TryAdd(name, Environment.GetEnvironmentVariable(name));
            Environment.SetEnvironmentVariable(name, value);
        }

        private T GetOptions<T>()
            where T : class
        {
            var context = new StartupContext($"/{StartupContext.APPDATA}={TempFolder}");
            var services = new ServiceCollection();

            Bootstrap.ConfigureOptions(services, Bootstrap.GetConfiguration(context));

            using var provider = services.BuildServiceProvider();

            return provider.GetRequiredService<IOptions<T>>().Value;
        }
    }
}
