using System.Collections.Generic;

namespace NzbDrone.Core.Statistics;

public class StatisticsFilter
{
    public List<int> TagIds { get; set; }
    public bool TagIdsNot { get; set; }
    public bool? Monitored { get; set; }
}
