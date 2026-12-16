using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameImportedEvent : IEvent
    {
        public List<int> GameIds { get; private set; }

        public GameImportedEvent(List<int> seriesIds)
        {
            GameIds = seriesIds;
        }
    }
}
