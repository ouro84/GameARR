using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class FileNameSampleServiceFixture : CoreTest<FileNameSampleService>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            var platforms = PlatformCatalog.All
                .Select((definition, index) => new Platform { Id = index + 1, Key = definition.Key, Name = definition.Name })
                .ToList();

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.FindByKey(It.IsAny<string>()))
                  .Returns<string>(key => platforms.Single(p => p.Key == key));

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(It.IsAny<int>()))
                  .Returns<int>(id => platforms.Single(p => p.Id == id));

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Quality.Unknown))
                  .Returns(new QualityDefinition(Quality.Unknown));

            Mocker.SetConstant<IBuildFileNames>(Mocker.Resolve<FileNameBuilder>());
        }

        [Test]
        public void should_show_a_plain_game_an_illegal_character_and_a_missing_year()
        {
            var expected = new[]
            {
                "Chrono Trigger (1995)",
                "The Legend of Zelda - Breath of the Wild (2017)",
                "Chrono Trigger - Crimson Echoes"
            };

            Subject.GetContentSamples(_namingConfig).Should().Equal(expected);
            Subject.GetGameFolderSamples(_namingConfig).Should().Equal(expected);
        }

        [Test]
        public void should_show_the_platform_of_the_game()
        {
            _namingConfig.StandardContentFormat = "{Game Title} [{Platform}] {[Custom Formats]}{-Release Group}";

            Subject.GetContentSamples(_namingConfig).First().Should().Be("Chrono Trigger [SNES] [Verified Dump]-RlsGrp");
            Subject.GetPortFolderSample(_namingConfig).Should().Be("SNES");
        }
    }
}
