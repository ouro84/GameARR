using System.Net;

namespace NzbDrone.Core.MetadataSource.Igdb;

public class IgdbKeysRefusedException : IgdbException
{
    public IgdbKeysRefusedException(HttpStatusCode twitchStatusCode)
        : base($"Twitch refused the IGDB keys (HTTP {(int)twitchStatusCode}). Check the Client ID and the Client Secret.")
    {
        TwitchStatusCode = twitchStatusCode;
    }

    // StatusCode is the one GameARR answers with
    public HttpStatusCode TwitchStatusCode { get; }
}
