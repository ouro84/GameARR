using NzbDrone.Core.GameStats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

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
    public static PortStatisticsResource ToResource(this PortStatistics model)
    {
        return new PortStatisticsResource
        {
            NextAiring = model.NextAiring,
            PreviousAiring = model.PreviousAiring,
            ContentFileCount = model.ContentFileCount,
            ContentCount = model.ContentCount,
            TotalContentCount = model.TotalContentCount,
            MonitoredContentCount = model.MonitoredContentCount,
            SizeOnDisk = model.SizeOnDisk,
            ReleaseGroups = model.ReleaseGroups,
            ReleaseTypes = model.ReleaseTypes,
            ContentFileQualities = model.ContentFileQualities
        };
    }
}
