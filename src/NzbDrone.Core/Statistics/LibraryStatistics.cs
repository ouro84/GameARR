using System.Collections.Generic;

namespace NzbDrone.Core.Statistics;

public class LibraryStatistics
{
    public int GameCount { get; set; }
    public int MonitoredGameCount { get; set; }
    public int CompletedGameCount { get; set; }
    public int ReleasedGameCount { get; set; }
    public int CancelledGameCount { get; set; }
    public int UpcomingGameCount { get; set; }
    public int DeletedGameCount { get; set; }
    public int PortCount { get; set; }
    public int CompletedPortCount { get; set; }
    public int TotalContentCount { get; set; }
    public int MonitoredContentCount { get; set; }
    public int DownloadedContentCount { get; set; }
    public int MissingContentCount { get; set; }
    public int UnreleasedContentCount { get; set; }
    public int ContentFileCount { get; set; }
    public long SizeOnDisk { get; set; }
    public List<QualityProfileStatistics> QualityProfileStatistics { get; set; }
    public List<QualityStatistics> QualityStatistics { get; set; }
    public List<TagStatistics> TagStatistics { get; set; }
}
