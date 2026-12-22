using Sonarr.Api.V5.Games;

namespace Sonarr.Api.V5.SeasonPass;

public class SeasonPassGameResource
{
    public int Id { get; set; }
    public bool? Monitored { get; set; }
    public List<SeasonResource> Seasons { get; set; } = [];
}
