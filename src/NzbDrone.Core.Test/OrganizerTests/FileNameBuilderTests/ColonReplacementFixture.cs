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
    public class ColonReplacementFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.Title = "CSI: Vegas")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameContents = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "What Happens in Vegas")
                            .With(e => e.PlatformId = 1)
                            .With(e => e.ContentNumber = 6)
                            .Build();

            _contentFile = new ContentFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "SonarrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_replace_colon_followed_by_space_with_space_dash_space_by_default()
        {
            _namingConfig.StandardContentFormat = "{Game Title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("CSI - Vegas");
        }

        [TestCase("CSI: Vegas", ColonReplacementFormat.Smart, "CSI - Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.Dash, "CSI- Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.Delete, "CSI Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.SpaceDash, "CSI - Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.SpaceDashSpace, "CSI - Vegas")]
        public void should_replace_colon_followed_by_space_with_expected_result(string gameTitle, ColonReplacementFormat replacementFormat, string expected)
        {
            _game.Title = gameTitle;
            _namingConfig.StandardContentFormat = "{Game Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildFileName(_content, _game, _contentFile)
                .Should().Be(expected);
        }

        [TestCase("Game:Title", ColonReplacementFormat.Smart, "Game-Title")]
        [TestCase("Game:Title", ColonReplacementFormat.Dash, "Game-Title")]
        [TestCase("Game:Title", ColonReplacementFormat.Delete, "GameTitle")]
        [TestCase("Game:Title", ColonReplacementFormat.SpaceDash, "Game -Title")]
        [TestCase("Game:Title", ColonReplacementFormat.SpaceDashSpace, "Game - Title")]
        public void should_replace_colon_with_expected_result(string gameTitle, ColonReplacementFormat replacementFormat, string expected)
        {
            _game.Title = gameTitle;
            _namingConfig.StandardContentFormat = "{Game Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildFileName(_content, _game, _contentFile)
                .Should().Be(expected);
        }

        [TestCase("Game: Title", ColonReplacementFormat.Custom, "\ua789", "Game\ua789 Title")]
        [TestCase("Game: Title", ColonReplacementFormat.Custom, "∶", "Game∶ Title")]
        public void should_replace_colon_with_custom_format(string gameTitle, ColonReplacementFormat replacementFormat, string customFormat, string expected)
        {
            _game.Title = gameTitle;
            _namingConfig.StandardContentFormat = "{Game Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;
            _namingConfig.CustomColonReplacementFormat = customFormat;

            Subject.BuildFileName(_content, _game, _contentFile)
                .Should().Be(expected);
        }
    }
}
