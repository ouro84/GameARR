using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameAddedEvent : IEvent
    {
        public Game Series { get; private set; }

        public GameAddedEvent(Game series)
        {
            Series = series;
        }
    }
}
