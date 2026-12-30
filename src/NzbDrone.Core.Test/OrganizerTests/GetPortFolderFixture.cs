using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class GetPortFolderFixture : CoreTest<FileNameBuilder>
    {
        private const int MegaDriveId = 20;

        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(MegaDriveId))
                  .Returns(new Platform { Id = MegaDriveId, Key = "megadrive", Name = "Mega Drive" });
        }

        [TestCase("{Platform}", "Mega Drive")]
        [TestCase("{platform}", "mega drive")]
        [TestCase("{Game.Title}.{Platform}", "Super.Mario.Bros.Mega Drive")]
        [TestCase("{Game Title} {Platform}", "Super Mario Bros. Mega Drive")]
        [TestCase("{Game Title}{ - Platform}", "Super Mario Bros. - Mega Drive")]
        [TestCase("{Platform:7}", "Mega...")]
        [TestCase("{Platform:-8}", "...Drive")]
        public void should_use_portFolderFormat_to_build_folder_name(string format, string expected)
        {
            _namingConfig.PortFolderFormat = format;

            var game = new Game { Title = "Super Mario Bros." };

            Subject.GetPortFolder(game, MegaDriveId, _namingConfig).Should().Be(expected);
        }

        [Test]
        public void should_use_the_platform_name_by_default()
        {
            Subject.GetPortFolder(new Game { Title = "Sonic" }, MegaDriveId).Should().Be("Mega Drive");
        }
    }
}
