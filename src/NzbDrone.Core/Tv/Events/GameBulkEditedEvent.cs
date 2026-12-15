using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameBulkEditedEvent : IEvent
    {
        public List<Game> Series { get; private set; }

        public GameBulkEditedEvent(List<Game> series)
        {
            Series = series;
        }
    }
}
