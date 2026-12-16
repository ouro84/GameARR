using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameBulkEditedEvent : IEvent
    {
        public List<Game> Games { get; private set; }

        public GameBulkEditedEvent(List<Game> series)
        {
            Games = series;
        }
    }
}
