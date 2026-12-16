using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameAddCompletedEvent : IEvent
    {
        public Game Game { get; private set; }

        public GameAddCompletedEvent(Game series)
        {
            Game = series;
        }
    }
}
