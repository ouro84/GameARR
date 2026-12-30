using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class ReservedDeviceNameFixture : CoreTest<FileNameBuilder>
    {
        private Game _game;
        private Content _content;
        private ContentFile _contentFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>
                    .CreateNew()
                    .With(s => s.Title = "Chrono Trigger")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameContents = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Crimson Echoes")
                            .With(e => e.PlatformId = 3)
                            .With(e => e.ContentNumber = 6)
                            .Build();

            _contentFile = new ContentFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "RlsGrp" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(3))
                  .Returns(new Platform { Id = 3, Key = "snes", Name = "SNES" });

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [TestCase("Con Game", "Con_Game")]
        [TestCase("Com1 Sat", "Com1_Sat")]
        public void should_replace_reserved_device_name_in_game_folder(string title, string expected)
        {
            _game.Title = title;
            _namingConfig.GameFolderFormat = "{Game.Title}";

            Subject.GetGameFolder(_game).Should().Be($"{expected}");
        }

        [TestCase("Con Game", "Con_Game")]
        [TestCase("Com1 Sat", "Com1_Sat")]
        public void should_replace_reserved_device_name_in_port_folder(string title, string expected)
        {
            _game.Title = title;
            _namingConfig.PortFolderFormat = "{Game.Title} - {Platform}";

            Subject.GetPortFolder(_game, 3).Should().Be($"{expected} - SNES");
        }

        [TestCase("Con Game", "Con_Game")]
        [TestCase("Com1 Sat", "Com1_Sat")]
        public void should_replace_reserved_device_name_in_file_name(string title, string expected)
        {
            _game.Title = title;
            _namingConfig.StandardContentFormat = "{Game.Title} - {Content Title}";

            Subject.BuildFileName(_content, _game, _contentFile).Should().Be($"{expected} - Crimson Echoes");
        }

        [TestCase("CON")]
        [TestCase("AUX")]
        [TestCase("nul")]
        [TestCase("COM1")]
        [TestCase("LPT\u00B2")]
        public void should_replace_a_title_that_is_a_reserved_device_name(string title)
        {
            _game.Title = title;
            _game.Year = 0;

            Subject.BuildFileName(_content, _game, _contentFile, ".sfc").Should().Be($"{title}_.sfc");
            Subject.GetGameFolder(_game).Should().Be($"{title}_");
        }

        [Test]
        public void should_replace_reserved_device_name_in_each_folder()
        {
            _game.Title = "CON";
            _namingConfig.GameFolderFormat = "{Game TitleFirstCharacter}\\{Game Title}";

            Subject.GetGameFolder(_game).Should().Be("C\\CON_".AsOsAgnostic());
        }

        [TestCase("Contra")]
        [TestCase("Auxiliary")]
        [TestCase("CON (1995)")]
        public void should_keep_a_title_that_only_starts_with_a_reserved_device_name(string title)
        {
            _game.Title = title;
            _game.Year = 0;

            Subject.BuildFileName(_content, _game, _contentFile, ".sfc").Should().Be($"{title}.sfc");
        }
    }
}
