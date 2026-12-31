using System;
using System.Collections.Generic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.GameStats
{
    public class GameStatistics : ResultSet
    {
        public int GameId { get; set; }
        public DateTime? NextAiring { get; set; }
        public DateTime? PreviousAiring { get; set; }
        public int ContentFileCount { get; set; }
        public int ContentCount { get; set; }
        public int TotalContentCount { get; set; }
        public int MonitoredContentCount { get; set; }
        public long SizeOnDisk { get; set; }
        public List<string> ReleaseGroups { get; set; }
        public List<PortStatistics> PortStatistics { get; set; }
    }
}
