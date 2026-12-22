using Sonarr.Api.V5.Games;

namespace Sonarr.Api.V5.Ports;

public class PortMonitorGameResource
{
    public int Id { get; set; }
    public bool? Monitored { get; set; }
    public List<PortResource> Ports { get; set; } = [];
}
