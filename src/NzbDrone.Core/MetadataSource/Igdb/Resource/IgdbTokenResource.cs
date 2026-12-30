using Newtonsoft.Json;

namespace NzbDrone.Core.MetadataSource.Igdb.Resource;

public class IgdbTokenResource
{
    [JsonProperty("access_token")]
    public string AccessToken { get; set; }

    [JsonProperty("expires_in")]
    public int ExpiresIn { get; set; }
}
