using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameContentsMonitoredChangedEvent : IEvent
    {
        public List<int> GameIds { get; private set; }

        public GameContentsMonitoredChangedEvent(List<int> seriesIds)
        {
            GameIds = seriesIds;
        }
    }
}
