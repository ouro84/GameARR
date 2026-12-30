using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class DefaultFormatFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Quality.Unknown))
                  .Returns(new QualityDefinition(Quality.Unknown));
        }

        [Test]
        public void should_rename_by_default()
        {
            _namingConfig.RenameContents.Should().BeTrue();
        }

        [TestCase("Chrono Trigger", 1995, "Chrono Trigger (1995)")]
        [TestCase("The Witness", 2016, "The Witness (2016)")]
        [TestCase("Chrono Trigger: Crimson Echoes", 0, "Chrono Trigger - Crimson Echoes")]
        [TestCase("The Legend of Zelda: Breath of the Wild", 2017, "The Legend of Zelda - Breath of the Wild (2017)")]
        [TestCase("\u30AF\u30ED\u30CE\u30FB\u30C8\u30EA\u30AC\u30FC", 1995, "\u30AF\u30ED\u30CE\u30FB\u30C8\u30EA\u30AC\u30FC (1995)")]
        [TestCase("\u0412\u0435\u0434\u044C\u043C\u0430\u043A", 2007, "\u0412\u0435\u0434\u044C\u043C\u0430\u043A (2007)")]
        [TestCase("Pok\u00E9mon\u2122 Gold", 1999, "Pok\u00E9mon\u2122 Gold (1999)")]
        [TestCase("Trackmania\u00B2 Stadium", 2013, "Trackmania\u00B2 Stadium (2013)")]
        [TestCase("Fate/stay night", 2004, "Fate+stay night (2004)")]
        [TestCase("Where in the World Is Carmen Sandiego?", 1985, "Where in the World Is Carmen Sandiego! (1985)")]
        [TestCase("Super Mario Bros.", 1985, "Super Mario Bros. (1985)")]
        public void should_name_the_file_and_the_folder_after_the_game(string title, int year, string expected)
        {
            var game = new Game { Title = title, Year = year };

            Subject.BuildFileName(new Content(), game, GivenContentFile(), ".sfc").Should().Be($"{expected}.sfc");
            Subject.GetGameFolder(game).Should().Be(expected);
        }

        [TestCase(ColonReplacementFormat.Delete, "The Legend of Zelda Breath of the Wild (2017)")]
        [TestCase(ColonReplacementFormat.Dash, "The Legend of Zelda- Breath of the Wild (2017)")]
        [TestCase(ColonReplacementFormat.SpaceDash, "The Legend of Zelda - Breath of the Wild (2017)")]
        [TestCase(ColonReplacementFormat.SpaceDashSpace, "The Legend of Zelda - Breath of the Wild (2017)")]
        [TestCase(ColonReplacementFormat.Smart, "The Legend of Zelda - Breath of the Wild (2017)")]
        [TestCase(ColonReplacementFormat.Custom, "The Legend of Zelda\uA789 Breath of the Wild (2017)")]
        public void should_replace_the_colon_of_a_title(ColonReplacementFormat colonReplacementFormat, string expected)
        {
            _namingConfig.ColonReplacementFormat = colonReplacementFormat;
            _namingConfig.CustomColonReplacementFormat = "\uA789";

            var game = new Game { Title = "The Legend of Zelda: Breath of the Wild", Year = 2017 };

            Subject.BuildFileName(new Content(), game, GivenContentFile(), ".xci").Should().Be($"{expected}.xci");
            Subject.GetGameFolder(game).Should().Be(expected);
        }

        [TestCase("{Game TitleThe} ({Game Year})", "Legend of Zelda - Breath of the Wild, The (2017)")]
        [TestCase("{Game TitleTheYear}", "Legend of Zelda - Breath of the Wild, The (2017)")]
        public void should_move_the_article_to_the_end(string format, string expected)
        {
            _namingConfig.StandardContentFormat = format;

            var game = new Game { Title = "The Legend of Zelda: Breath of the Wild", Year = 2017 };

            Subject.BuildFileName(new Content(), game, GivenContentFile(), ".xci").Should().Be($"{expected}.xci");
        }

        [TestCase("\u30DD\u30B1\u30E2\u30F3", "\u30DD\u30B1\u30E2\u30F3")]
        [TestCase("Pok\u00E9mon\u2122 Gold", "Pokemon\u2122 Gold")]
        [TestCase("Trackmania\u00B2 Stadium", "Trackmania\u00B2 Stadium")]
        public void should_only_simplify_latin_letters_in_a_clean_title(string title, string expected)
        {
            _namingConfig.StandardContentFormat = "{Game CleanTitle}";

            Subject.BuildFileName(new Content(), new Game { Title = title }, GivenContentFile(), ".gb").Should().Be($"{expected}.gb");
        }

        private static ContentFile GivenContentFile()
        {
            return new ContentFile { Quality = new QualityModel(Quality.Unknown) };
        }
    }
}
