using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]

    public class GetGameFolderFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [TestCase("Chrono Trigger", "{Game Title}", "Chrono Trigger")]
        [TestCase("Chrono Trigger", "{Game.Title}", "Chrono.Trigger")]
        [TestCase("Fate/stay night", "{Game Title}", "Fate+stay night")]
        [TestCase("Super Mario Bros.", "{Game.Title}", "Super.Mario.Bros")]
        [TestCase(".hack", "{Game.Title}", "hack")]
        [TestCase("Chrono Trigger", ".{Game.Title}.", "Chrono.Trigger")]
        public void should_use_gameFolderFormat_to_build_folder_name(string gameTitle, string format, string expected)
        {
            _namingConfig.GameFolderFormat = format;

            var game = new Game { Title = gameTitle };

            Subject.GetGameFolder(game).Should().Be(expected);
        }
    }
}
