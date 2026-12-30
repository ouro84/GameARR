using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MetadataSource.Igdb;

// Not a record: its generated ToString would print the secret.
public class IgdbKeys
{
    public IgdbKeys(string clientId, string clientSecret)
    {
        ClientId = clientId;
        ClientSecret = clientSecret;
    }

    public string ClientId { get; }
    public string ClientSecret { get; }

    public bool AreSet => ClientId.IsNotNullOrWhiteSpace() && ClientSecret.IsNotNullOrWhiteSpace();
}
