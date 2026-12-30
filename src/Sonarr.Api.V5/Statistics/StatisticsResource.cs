using NzbDrone.Core.Statistics;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Statistics;

public class StatisticsResource : RestResource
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
    public required List<QualityProfileStatisticsResource> QualityProfileStatistics { get; set; }
    public required List<QualityStatisticsResource> QualityStatistics { get; set; }
    public required List<TagStatisticsResource> TagStatistics { get; set; }
}

public static class StatisticsResourceMapper
{
    public static StatisticsResource MapToResource(this LibraryStatistics model)
    {
        return new StatisticsResource
        {
            GameCount = model.GameCount,
            MonitoredGameCount = model.MonitoredGameCount,
            CompletedGameCount = model.CompletedGameCount,
            ReleasedGameCount = model.ReleasedGameCount,
            CancelledGameCount = model.CancelledGameCount,
            UpcomingGameCount = model.UpcomingGameCount,
            DeletedGameCount = model.DeletedGameCount,
            PortCount = model.PortCount,
            CompletedPortCount = model.CompletedPortCount,
            TotalContentCount = model.TotalContentCount,
            MonitoredContentCount = model.MonitoredContentCount,
            DownloadedContentCount = model.DownloadedContentCount,
            MissingContentCount = model.MissingContentCount,
            UnreleasedContentCount = model.UnreleasedContentCount,
            ContentFileCount = model.ContentFileCount,
            SizeOnDisk = model.SizeOnDisk,
            QualityProfileStatistics = model.QualityProfileStatistics.ConvertAll(QualityProfileStatisticsResourceMapper.MapToResource),
            QualityStatistics = model.QualityStatistics.ConvertAll(QualityStatisticsResourceMapper.MapToResource),
            TagStatistics = model.TagStatistics.ConvertAll(TagStatisticsResourceMapper.MapToResource)
        };
    }
}
