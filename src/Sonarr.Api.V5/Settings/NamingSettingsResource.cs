using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Settings;

public class NamingSettingsResource : RestResource
{
    public bool RenameContents { get; set; }
    public bool ReplaceIllegalCharacters { get; set; }
    public int ColonReplacementFormat { get; set; }
    public string? CustomColonReplacementFormat { get; set; }
    public int MultiContentStyle { get; set; }
    public string? StandardContentFormat { get; set; }
    public string? GameFolderFormat { get; set; }
    public string? PortFolderFormat { get; set; }
}
