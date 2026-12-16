using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Tv
{
    public class MonitoringOptions : IEmbeddedDocument
    {
        public bool IgnoreContentsWithFiles { get; set; }
        public bool IgnoreContentsWithoutFiles { get; set; }
        public MonitorTypes Monitor { get; set; }
    }

    public enum MonitorTypes
    {
        Unknown,
        All,
        Future,
        Missing,
        Existing,
        FirstSeason,
        LastSeason,

        [Obsolete]
        LatestSeason,

        Pilot,
        Recent,
        MonitorSpecials,
        UnmonitorSpecials,
        None,
        Skip
    }

    public enum NewItemMonitorTypes
    {
        All,
        None
    }
}
