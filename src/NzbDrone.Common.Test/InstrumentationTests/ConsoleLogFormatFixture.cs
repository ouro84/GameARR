using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Test.Common;

namespace NzbDrone.Common.Test.InstrumentationTests
{
    [TestFixture]
    public class ConsoleLogFormatFixture : TestBase
    {
        private const string Variable = "GAMEARR__LOG__CONSOLEFORMAT";
        private const string SonarrVariable = "SONARR__LOG__CONSOLEFORMAT";

        private string _previousValue;
        private string _previousSonarrValue;

        [SetUp]
        public void Setup()
        {
            _previousValue = Environment.GetEnvironmentVariable(Variable);
            _previousSonarrValue = Environment.GetEnvironmentVariable(SonarrVariable);
        }

        [TearDown]
        public void TearDown()
        {
            Environment.SetEnvironmentVariable(Variable, _previousValue);
            Environment.SetEnvironmentVariable(SonarrVariable, _previousSonarrValue);
        }

        [Test]
        public void should_read_the_format_of_the_console()
        {
            Environment.SetEnvironmentVariable(Variable, "Clef");

            NzbDroneLogger.GetConsoleLogFormat().Should().Be(ConsoleLogFormat.Clef);
        }

        [Test]
        public void should_ignore_a_variable_meant_for_sonarr()
        {
            Environment.SetEnvironmentVariable(Variable, null);
            Environment.SetEnvironmentVariable(SonarrVariable, "Clef");

            NzbDroneLogger.GetConsoleLogFormat().Should().Be(ConsoleLogFormat.Standard);
        }
    }
}
