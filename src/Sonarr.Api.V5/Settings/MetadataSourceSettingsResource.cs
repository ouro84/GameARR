using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Settings;

public class MetadataSourceSettingsResource : RestResource
{
    public string? IgdbClientId { get; set; }

    // Never the secret itself: a placeholder when there is one, empty otherwise
    public string? IgdbClientSecret { get; set; }

    // Read-only: the environment variable is set, so the saved key is not used
    public bool IgdbClientIdFromEnvironment { get; set; }
    public bool IgdbClientSecretFromEnvironment { get; set; }
}
