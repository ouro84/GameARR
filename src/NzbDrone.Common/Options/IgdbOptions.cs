using Microsoft.Extensions.Configuration;

namespace NzbDrone.Common.Options;

// Read from flat environment variables, the ones .env.example lists, not from a "GameARR:" section.
public class IgdbOptions
{
    [ConfigurationKeyName("IGDB_CLIENT_ID")]
    public string ClientId { get; set; }

    [ConfigurationKeyName("IGDB_CLIENT_SECRET")]
    public string ClientSecret { get; set; }

    // Replaced by the integration tests, which answer in place of Twitch and IGDB
    [ConfigurationKeyName("IGDB_TOKEN_URL")]
    public string TokenUrl { get; set; } = "https://id.twitch.tv/oauth2/token";

    [ConfigurationKeyName("IGDB_GAMES_URL")]
    public string GamesUrl { get; set; } = "https://api.igdb.com/v4/games";
}
