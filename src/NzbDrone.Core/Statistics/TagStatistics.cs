namespace NzbDrone.Core.Statistics;

public class TagStatistics
{
    public int TagId { get; set; }
    public string Label { get; set; }
    public int GameCount { get; set; }
    public int ContentFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}
