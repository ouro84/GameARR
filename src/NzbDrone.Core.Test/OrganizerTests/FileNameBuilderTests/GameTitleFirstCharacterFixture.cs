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
    public class GameTitleFirstCharacterFixture : CoreTest<FileNameBuilder>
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

        [TestCase("The Mist", "M - The Mist")]
        [TestCase("A", "A - A")]
        [TestCase("30 Rock", "3 - 30 Rock")]
        [TestCase("The '80s Greatest", "8 - The '80s Greatest")]
        [TestCase("좀비버스", "좀 - 좀비버스")]
        [TestCase("¡Mucha Lucha!", "M - ¡Mucha Lucha!")]
        [TestCase(".hack", "H - hack")]
        [TestCase("Ütopya", "U - Ütopya")]
        [TestCase("Æon Flux", "A - Æon Flux")]
        [TestCase("+", "_ - +")]
        public void should_name_the_game_after_its_first_character(string title, string expected)
        {
            _game.Title = title;
            _namingConfig.StandardContentFormat = "{Game TitleFirstCharacter} - {Game Title}";

            Subject.BuildFileName(new Content(), _game, new ContentFile { IsFolder = true }).Should().Be(expected);
        }

        [Test]
        public void should_be_able_to_use_lower_case_first_character()
        {
            _game.Title = "Westworld";
            _namingConfig.StandardContentFormat = "{game titlefirstcharacter} - {game title}";

            Subject.BuildFileName(new Content(), _game, new ContentFile { IsFolder = true }).Should().Be("w - westworld");
        }
    }
}
