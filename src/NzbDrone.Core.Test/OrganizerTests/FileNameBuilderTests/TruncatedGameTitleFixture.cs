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

    public class TruncatedGameTitleFixture : CoreTest<FileNameBuilder>
    {
        private Game _game;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>
                    .CreateNew()
                    .With(s => s.Title = "Game Title")
                    .Build();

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

        [TestCase("{Game Title:16}", "The Fantastic...")]
        [TestCase("{Game TitleThe:17}", "Fantastic Life...")]
        [TestCase("{Game CleanTitle:-13}", "...Mr. Sisko")]
        public void should_truncate_game_title(string format, string expected)
        {
            _game.Title = "The Fantastic Life of Mr. Sisko";
            _namingConfig.GameFolderFormat = format;

            var result = Subject.GetGameFolder(_game, _namingConfig);
            result.Should().Be(expected);
        }

        [Test]
        public void should_shorten_a_title_too_long_for_a_file_name_and_keep_the_year()
        {
            _game.Title = new string('a', 300);
            _game.Year = 1995;

            var result = Subject.BuildFileName(new Content(), _game, new ContentFile { Quality = new QualityModel(Quality.Unknown) }, ".sfc");

            result.Should().Be($"{new string('a', 244)} (1995).sfc");
            result.GetByteCount().Should().Be(255);
        }

        [Test]
        public void should_count_the_bytes_of_a_title_too_long()
        {
            _game.Title = string.Concat(Enumerable.Repeat("\u6642", 100));
            _game.Year = 1995;

            var result = Subject.BuildFileName(new Content(), _game, new ContentFile { Quality = new QualityModel(Quality.Unknown) }, ".sfc");

            result.Should().Be($"{string.Concat(Enumerable.Repeat("\u6642", 81))} (1995).sfc");
        }

        [Test]
        public void should_shorten_a_title_too_long_for_a_folder_and_keep_the_year()
        {
            _game.Title = new string('a', 300);
            _game.Year = 1995;

            Subject.GetGameFolder(_game).Should().Be($"{new string('a', 248)} (1995)");
        }

        [Test]
        public void should_shorten_the_content_title_before_the_game_title()
        {
            _game.Title = new string('a', 200);
            _namingConfig.StandardContentFormat = "{Game Title} - {Content Title}";

            var content = new Content { Title = new string('b', 200) };
            var result = Subject.BuildFileName(content, _game, new ContentFile { Quality = new QualityModel(Quality.Unknown) }, ".sfc");

            result.Should().Be($"{new string('a', 200)} - {new string('b', 45)}....sfc");
        }
    }
}
