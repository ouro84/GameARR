using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameAddCompletedEvent : IEvent
    {
        public Game Series { get; private set; }

        public GameAddCompletedEvent(Game series)
        {
            Series = series;
        }
    }
}
