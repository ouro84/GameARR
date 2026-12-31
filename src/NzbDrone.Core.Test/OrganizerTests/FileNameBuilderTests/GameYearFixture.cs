using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class GameYearFixture : CoreTest<FileNameBuilder>
    {
        private Game _game;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>
                    .CreateNew()
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameContents = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [TestCase("The Witness", 2016, "2016 - The Witness")]
        [TestCase("A", 2021, "2021 - A")]
        [TestCase("Chrono Trigger", 1995, "1995 - Chrono Trigger")]
        public void should_name_the_game_after_its_year(string title, int year, string expected)
        {
            _game.Title = title;
            _game.Year = year;
            _namingConfig.StandardContentFormat = "{Game Year} - {Game Title}";

            Subject.BuildFileName(new Content(), _game, new ContentFile { IsFolder = true }).Should().Be(expected);
        }

        [TestCase("{Game Title} ({Game Year})", "Crimson Echoes")]
        [TestCase("{Game Title} [{Game Year}]", "Crimson Echoes")]
        [TestCase("{Game Title} {(Game Year)}", "Crimson Echoes")]
        [TestCase("{Game Title} {[Game Year]}", "Crimson Echoes")]
        [TestCase("{Game.Title}.({Game.Year})", "Crimson.Echoes")]
        [TestCase("{game title} ({game year})", "crimson echoes")]
        [TestCase("({Game Year}) {Game Title}", "Crimson Echoes")]
        [TestCase("{Game Title} ({Game Year}) {IgdbId}", "Crimson Echoes 38266")]
        [TestCase("{Game Title} - {Game Year}", "Crimson Echoes")]
        [TestCase("{Game TitleYear}", "Crimson Echoes")]
        public void should_leave_no_trace_of_a_missing_year(string format, string expected)
        {
            _game.Title = "Crimson Echoes";
            _game.Year = 0;
            _game.IgdbId = 38266;
            _namingConfig.StandardContentFormat = format;

            Subject.BuildFileName(new Content(), _game, new ContentFile(), ".sfc")
                   .Should().Be($"{expected}.sfc");
        }

        [Test]
        public void should_keep_the_parentheses_of_a_title_without_year()
        {
            _game.Title = "Bravely () Default";
            _game.Year = 0;

            Subject.BuildFileName(new Content(), _game, new ContentFile { IsFolder = true }).Should().Be("Bravely () Default");
        }
    }
}
