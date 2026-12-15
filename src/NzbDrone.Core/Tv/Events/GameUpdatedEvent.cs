using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameUpdatedEvent : IEvent
    {
        public Game Series { get; private set; }

        public GameUpdatedEvent(Game series)
        {
            Series = series;
        }
    }
}
