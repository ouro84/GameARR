using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.SeriesStats;

namespace Sonarr.Api.V5.Games;

public class PortStatisticsResource
{
    public DateTime? NextAiring { get; set; }
    public DateTime? PreviousAiring { get; set; }
    public int ContentFileCount { get; set; }
    public int ContentCount { get; set; }
    public int TotalContentCount { get; set; }
    public int MonitoredContentCount { get; set; }
    public long SizeOnDisk { get; set; }
    public List<string>? ReleaseGroups { get; set; }
    public List<ReleaseType>? ReleaseTypes { get; set; }
    public List<Quality>? ContentFileQualities { get; set; }

    public decimal PercentOfContents
    {
        get
        {
            if (ContentCount == 0)
            {
                return 0;
            }

            return (decimal)ContentFileCount / (decimal)ContentCount * 100;
        }
    }
}

public static class PortStatisticsResourceMapper
{
    public static PortStatisticsResource ToResource(this SeasonStatistics model)
    {
        return new PortStatisticsResource
        {
            NextAiring = model.NextAiring,
            PreviousAiring = model.PreviousAiring,
            ContentFileCount = model.EpisodeFileCount,
            ContentCount = model.EpisodeCount,
            TotalContentCount = model.TotalEpisodeCount,
            MonitoredContentCount = model.MonitoredEpisodeCount,
            SizeOnDisk = model.SizeOnDisk,
            ReleaseGroups = model.ReleaseGroups,
            ReleaseTypes = model.ReleaseTypes,
            ContentFileQualities = model.EpisodeFileQualities
        };
    }
}
