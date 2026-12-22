using NzbDrone.Core.Statistics;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Statistics;

public class StatisticsResource : RestResource
{
    public int GameCount { get; set; }
    public int MonitoredGameCount { get; set; }
    public int CompletedGameCount { get; set; }
    public int ContinuingGameCount { get; set; }
    public int EndedGameCount { get; set; }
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
            GameCount = model.SeriesCount,
            MonitoredGameCount = model.MonitoredSeriesCount,
            CompletedGameCount = model.CompletedSeriesCount,
            ContinuingGameCount = model.ContinuingSeriesCount,
            EndedGameCount = model.EndedSeriesCount,
            UpcomingGameCount = model.UpcomingSeriesCount,
            DeletedGameCount = model.DeletedSeriesCount,
            PortCount = model.SeasonCount,
            CompletedPortCount = model.CompletedSeasonCount,
            TotalContentCount = model.TotalEpisodeCount,
            MonitoredContentCount = model.MonitoredEpisodeCount,
            DownloadedContentCount = model.DownloadedEpisodeCount,
            MissingContentCount = model.MissingEpisodeCount,
            UnreleasedContentCount = model.UnairedEpisodeCount,
            ContentFileCount = model.EpisodeFileCount,
            SizeOnDisk = model.SizeOnDisk,
            QualityProfileStatistics = model.QualityProfileStatistics.ConvertAll(QualityProfileStatisticsResourceMapper.MapToResource),
            QualityStatistics = model.QualityStatistics.ConvertAll(QualityStatisticsResourceMapper.MapToResource),
            TagStatistics = model.TagStatistics.ConvertAll(TagStatisticsResourceMapper.MapToResource)
        };
    }
}
