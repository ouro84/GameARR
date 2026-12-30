using Microsoft.Extensions.Configuration;

namespace NzbDrone.Common.Options;

// Read from flat environment variables, the ones .env.example lists, not from a "Sonarr:" section.
public class IgdbOptions
{
    [ConfigurationKeyName("IGDB_CLIENT_ID")]
    public string ClientId { get; set; }

    [ConfigurationKeyName("IGDB_CLIENT_SECRET")]
    public string ClientSecret { get; set; }
}
