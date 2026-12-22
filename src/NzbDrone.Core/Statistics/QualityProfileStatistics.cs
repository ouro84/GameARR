namespace NzbDrone.Core.Statistics;

public class QualityProfileStatistics
{
    public int QualityProfileId { get; set; }
    public string Name { get; set; }
    public int GameCount { get; set; }
    public int ContentFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}
