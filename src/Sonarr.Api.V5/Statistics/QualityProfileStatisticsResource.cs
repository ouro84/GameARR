using NzbDrone.Core.Statistics;

namespace Sonarr.Api.V5.Statistics;

public class QualityProfileStatisticsResource
{
    public int QualityProfileId { get; set; }
    public required string Name { get; set; }
    public int GameCount { get; set; }
    public int ContentFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}

public static class QualityProfileStatisticsResourceMapper
{
    public static QualityProfileStatisticsResource MapToResource(this QualityProfileStatistics model)
    {
        return new QualityProfileStatisticsResource
        {
            QualityProfileId = model.QualityProfileId,
            Name = model.Name,
            GameCount = model.SeriesCount,
            ContentFileCount = model.EpisodeFileCount,
            SizeOnDisk = model.SizeOnDisk
        };
    }
}
