using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Options;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Test.Configuration
{
    [TestFixture]
    public class InstanceNameFixture : CoreTest<ConfigFileProvider>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ICacheManager>(new CacheManager());

            Mocker.GetMock<IAppFolderInfo>()
                .SetupGet(c => c.AppDataFolder)
                .Returns(TempFolder);

            Mocker.SetConstant(Options.Create(new AuthOptions()));
            Mocker.SetConstant(Options.Create(new AppOptions()));
            Mocker.SetConstant(Options.Create(new ServerOptions()));
            Mocker.SetConstant(Options.Create(new LogOptions()));
        }

        private void GivenInstanceNameInConfigFile(string instanceName)
        {
            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.FileExists(It.IsAny<string>()))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.ReadAllText(It.IsAny<string>()))
                .Returns($"<Config><InstanceName>{instanceName}</InstanceName></Config>");
        }

        [TestCase("Sonarr")]
        [TestCase("Sonarr 4K")]
        public void should_replace_the_name_that_an_old_config_file_holds(string instanceName)
        {
            GivenInstanceNameInConfigFile(instanceName);

            Subject.InstanceName.Should().Be("GameARR");
        }

        [TestCase("GameARR")]
        [TestCase("GameARR 4K")]
        public void should_keep_a_name_that_starts_with_the_name_of_the_application(string instanceName)
        {
            GivenInstanceNameInConfigFile(instanceName);

            Subject.InstanceName.Should().Be(instanceName);
        }

        [TestCase("GameARR", true)]
        [TestCase("My GameARR", true)]
        [TestCase("Sonarr", false)]
        public void should_only_accept_a_name_that_starts_or_ends_with_the_name_of_the_application(string instanceName, bool valid)
        {
            var validator = new InlineValidator<TestSettings>();
            validator.RuleFor(s => s.Name).StartsOrEndsWithAppName();

            validator.Validate(new TestSettings { Name = instanceName }).IsValid.Should().Be(valid);
        }

        private class TestSettings
        {
            public string Name { get; set; }
        }
    }
}
