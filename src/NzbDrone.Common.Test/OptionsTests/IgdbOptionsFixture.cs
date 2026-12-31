using System.Collections.Generic;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using NzbDrone.Common.Options;

namespace NzbDrone.Common.Test.OptionsTests
{
    [TestFixture]
    public class IgdbOptionsFixture
    {
        [Test]
        public void should_read_the_names_listed_in_the_env_example()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    { "IGDB_CLIENT_ID", "id" },
                    { "IGDB_CLIENT_SECRET", "secret" }
                })
                .Build();

            var options = configuration.Get<IgdbOptions>();

            options.ClientId.Should().Be("id");
            options.ClientSecret.Should().Be("secret");
        }

        [Test]
        public void should_ask_twitch_and_igdb_by_default()
        {
            var options = new IgdbOptions();

            options.TokenUrl.Should().Be("https://id.twitch.tv/oauth2/token");
            options.GamesUrl.Should().Be("https://api.igdb.com/v4/games");
        }

        [Test]
        public void should_read_other_addresses()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    { "IGDB_TOKEN_URL", "http://127.0.0.1:1/token" },
                    { "IGDB_GAMES_URL", "http://127.0.0.1:1/games" }
                })
                .Build();

            var options = configuration.Get<IgdbOptions>();

            options.TokenUrl.Should().Be("http://127.0.0.1:1/token");
            options.GamesUrl.Should().Be("http://127.0.0.1:1/games");
        }
    }
}
