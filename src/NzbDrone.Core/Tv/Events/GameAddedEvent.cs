using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameAddedEvent : IEvent
    {
        public Game Game { get; private set; }

        public GameAddedEvent(Game series)
        {
            Game = series;
        }
    }
}
