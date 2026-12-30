using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class OriginalTitleFixture : CoreTest<FileNameBuilder>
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

            _content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Crimson Echoes")
                            .With(e => e.PlatformId = 15)
                            .With(e => e.ContentNumber = 6)
                            .Build();

            _contentFile = new ContentFile { Id = 5, Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "RlsGrp" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameContents = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_include_original_title_if_not_current_file_name()
        {
            _contentFile.SceneName = "chrono.trigger.usa.snes";
            _contentFile.RelativePath = "Chrono Trigger (USA)";
            _namingConfig.StandardContentFormat = "{Game Title} - {Content Title} {[Original Title]}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger - Crimson Echoes [chrono.trigger.usa.snes]");
        }

        [Test]
        public void should_include_current_filename_if_not_renaming_files()
        {
            _contentFile.SceneName = "chrono.trigger.usa.snes";
            _namingConfig.RenameContents = false;

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("chrono.trigger.usa.snes");
        }

        [Test]
        public void should_include_current_filename_if_not_including_game_title()
        {
            _contentFile.RelativePath = "Chrono Trigger (USA)";
            _namingConfig.StandardContentFormat = "{Original Title} {Quality Title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger (USA) HDTV-720p");
        }

        [Test]
        public void should_not_include_current_filename_if_including_game_title()
        {
            _contentFile.RelativePath = "Chrono Trigger (USA)";
            _namingConfig.StandardContentFormat = "{Game Title} {[Original Title]}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger");
        }

        [Test]
        public void should_include_current_filename_for_new_file_if_including_game_title()
        {
            _contentFile.Id = 0;
            _contentFile.RelativePath = "Chrono Trigger (USA)";
            _namingConfig.StandardContentFormat = "{Game Title} {[Original Title]}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger [Chrono Trigger (USA)]");
        }
    }
}
