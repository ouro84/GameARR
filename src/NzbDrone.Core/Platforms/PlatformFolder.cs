namespace NzbDrone.Core.Platforms;

// The folder that the user chose for a Platform
public class PlatformFolder
{
    public int PlatformId { get; set; }
    public string PlatformKey { get; set; }
    public string PlatformName { get; set; }
    public string Path { get; set; }
}
