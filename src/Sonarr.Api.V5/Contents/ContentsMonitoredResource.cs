namespace Sonarr.Api.V5.Contents;

public class ContentsMonitoredResource
{
    public required List<int> ContentIds { get; set; }
    public bool Monitored { get; set; }
}
