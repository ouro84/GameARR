using System.IO;
using System.Linq;
using System.Net;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Integration.Test
{
    [TestFixture]
    public class AddGameFixture : GameIntegrationTest
    {
        private const int ChronoTrigger = 1802;

        private static readonly string[] Platforms = ["SNES", "Wii", "PS1", "PS3", "PSP", "DS"];

        protected override void InitializeTestTarget()
        {
            base.InitializeTestTarget();

            Services.AddIgdbEntries("game-1802.json", "descendants-1802.json");
            Services.SetIgdbSearchResults("search-chrono-trigger.json");
        }

        [SetUp]
        public void SetUp()
        {
            GivenIgdbKeys();
        }

        [TearDown]
        public void TearDown()
        {
            Games.All().ForEach(g => Games.Delete(g.Id));
        }

        [Test]
        public void should_ask_for_the_igdb_keys_when_there_are_none()
        {
            GivenIgdbKeys(string.Empty, string.Empty);

            Games.InvalidLookup("Chrono Trigger", HttpStatusCode.ServiceUnavailable).Should().Contain("IGDB");
        }

        [Test]
        public void should_find_a_game_by_its_name()
        {
            var game = Games.Lookup("Chrono Trigger").First();

            game.IgdbId.Should().Be(ChronoTrigger);
            game.Title.Should().Be("Chrono Trigger");
            game.Id.Should().Be(0);
            game.Ports.Select(p => p.Title).Should().BeEquivalentTo(Platforms);
        }

        [Test]
        public void should_add_a_game_with_the_chosen_platforms()
        {
            var game = AddGame(Games.Lookup("Chrono Trigger").First(), "SNES", "DS");

            game.IgdbId.Should().Be(ChronoTrigger);
            game.Path.Should().Be(Path.Combine(LibraryFolder, Path.GetFileName(game.Path)));
            game.Ports.Select(p => p.Title).Should().BeEquivalentTo(Platforms);
            game.Ports.Where(p => p.Monitored).Select(p => p.Title).Should().BeEquivalentTo("SNES", "DS");

            var contents = Contents.All(ForGame(game.Id));

            contents.Should().OnlyContain(c => c.ContentNumber == 1 && !c.HasFile);
            contents.Select(c => c.PlatformId).Should().BeEquivalentTo(game.Ports.Select(p => p.PlatformId));
            contents.Where(c => c.Monitored).Select(c => c.PlatformId).Should()
                .BeEquivalentTo(game.Ports.Where(p => p.Monitored).Select(p => p.PlatformId));
        }

        [Test]
        public void should_delete_a_game()
        {
            var game = AddGame(Games.Lookup("Chrono Trigger").First(), "SNES");

            Games.Delete(game.Id);

            Games.All().Should().BeEmpty();
            Games.InvalidGet(game.Id);
            Contents.All(ForGame(game.Id)).Should().BeEmpty();
        }
    }
}
