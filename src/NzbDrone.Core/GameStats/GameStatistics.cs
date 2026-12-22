using System;
using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.GameStats
{
    public class GameStatistics : ResultSet
    {
        public int GameId { get; set; }
        public DateTime? NextAiring { get; set; }
        public DateTime? PreviousAiring { get; set; }
        public DateTime? LastAired { get; set; }
        public int ContentFileCount { get; set; }
        public int ContentCount { get; set; }
        public int TotalContentCount { get; set; }
        public int MonitoredContentCount { get; set; }
        public long SizeOnDisk { get; set; }
        public List<string> ReleaseGroups { get; set; }
        public List<ReleaseType> ReleaseTypes { get; set; }
        public List<Quality> ContentFileQualities { get; set; }
        public List<PortStatistics> PortStatistics { get; set; }
    }
}
