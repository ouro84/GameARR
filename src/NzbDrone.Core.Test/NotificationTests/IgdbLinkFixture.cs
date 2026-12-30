using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Gotify;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class IgdbLinkFixture : CoreTest<Gotify>
    {
        private const string Url = "https://www.igdb.com/games/chrono-trigger";

        // IGDB gives neither the IMDb nor the TVMaze identifier
        private static readonly int[] AllLinks = [(int)MetadataLinkType.Imdb, (int)MetadataLinkType.Igdb, (int)MetadataLinkType.Tvmaze];

        private readonly Game _game = new() { IgdbId = 1802, Title = "Chrono Trigger", TitleSlug = "chrono-trigger" };

        [Test]
        public void should_link_to_the_igdb_page_of_the_game()
        {
            var link = NotificationMetadataLinkGenerator.GenerateLinks(_game, AllLinks).Should().ContainSingle().Subject;

            link.Type.Should().Be(MetadataLinkType.Igdb);
            link.Link.Should().Be(Url);
        }

        [Test]
        public void should_leave_out_the_links_without_a_url()
        {
            GotifyMessage sent = null;

            Mocker.GetMock<IGotifyProxy>()
                  .Setup(p => p.SendNotification(It.IsAny<GotifyMessage>(), It.IsAny<GotifySettings>()))
                  .Callback<GotifyMessage, GotifySettings>((message, _) => sent = message);

            Subject.Definition = new NotificationDefinition { Settings = new GotifySettings { MetadataLinks = AllLinks } };
            Subject.OnGameAdd(new GameAddMessage { Game = _game, Message = "Added" });

            sent.Message.Split('\n').Where(l => l.StartsWith('[')).Select(l => l.Trim()).Should().Equal($"[IGDB]({Url})");
            sent.Extras.ClientNotification.Click.Url.Should().Be(Url);
        }
    }
}
