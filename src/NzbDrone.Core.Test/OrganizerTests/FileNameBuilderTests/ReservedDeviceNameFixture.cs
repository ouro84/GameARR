using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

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

            _contentFile = new ContentFile { ReleaseGroup = "RlsGrp" };

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(3))
                  .Returns(new Platform { Id = 3, Key = "snes", Name = "SNES" });

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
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
            Subject.BuildFileName(_content, _game, new ContentFile { IsFolder = true }).Should().Be($"{title}_");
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
