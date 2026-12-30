using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class BuildFilePathFixture : CoreTest<FileNameBuilder>
    {
        private const int SnesId = 3;

        private NamingConfig _namingConfig;
        private Content _content;
        private ContentFile _contentFile;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            _content = new Content { Title = "Chrono Trigger", PlatformId = SnesId };

            _contentFile = Builder<ContentFile>.CreateNew()
                .With(s => s.Quality = new QualityModel(Quality.Unknown))
                .With(s => s.SceneName = "Chrono.Trigger.USA.SNES-RlsGrp")
                .Build();

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Quality.Unknown))
                  .Returns(new QualityDefinition(Quality.Unknown));

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(SnesId))
                  .Returns(new Platform { Id = SnesId, Key = "snes", Name = "SNES" });
        }

        [TestCase(true, "{Platform}", @"C:\Test\Chrono Trigger\SNES\Chrono Trigger (1995).sfc")]
        [TestCase(true, "Platform {Platform}", @"C:\Test\Chrono Trigger\Platform SNES\Chrono Trigger (1995).sfc")]
        [TestCase(false, "{Platform}", @"C:\Test\Chrono Trigger\Chrono Trigger (1995).sfc")]
        public void should_build_the_path_from_the_default_format(bool usePortFolder, string portFolderFormat, string expectedPath)
        {
            _namingConfig.PortFolderFormat = portFolderFormat;

            var game = new Game
            {
                Title = "Chrono Trigger",
                Year = 1995,
                Path = @"C:\Test\Chrono Trigger".AsOsAgnostic(),
                SeasonFolder = usePortFolder
            };

            Subject.BuildFilePath(_content, game, _contentFile, ".sfc").Should().Be(expectedPath.AsOsAgnostic());
        }

        [Test]
        public void should_keep_the_original_name_when_renaming_is_disabled()
        {
            _namingConfig.RenameContents = false;

            var game = new Game
            {
                Title = "Chrono Trigger",
                Path = @"C:\Test\Chrono Trigger".AsOsAgnostic()
            };

            Subject.BuildFilePath(_content, game, _contentFile, ".sfc")
                   .Should().Be(@"C:\Test\Chrono Trigger\Chrono.Trigger.USA.SNES-RlsGrp.sfc".AsOsAgnostic());
        }

        [Test]
        public void should_clean_port_folder_when_it_contains_illegal_characters_in_game_title()
        {
            _namingConfig.PortFolderFormat = "{Game Title} {Platform}";

            var game = new Game
            {
                Title = "Chrono Trigger: Crimson Echoes",
                Path = @"C:\Test\Crimson Echoes".AsOsAgnostic(),
                SeasonFolder = true
            };

            Subject.BuildFilePath(_content, game, _contentFile, ".sfc")
                   .Should().Be(@"C:\Test\Crimson Echoes\Chrono Trigger - Crimson Echoes SNES\Chrono Trigger - Crimson Echoes.sfc".AsOsAgnostic());
        }
    }
}
