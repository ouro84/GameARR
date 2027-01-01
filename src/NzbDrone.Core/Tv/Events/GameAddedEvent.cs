using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameAddedEvent : IEvent
    {
        public Game Game { get; private set; }

        // Its Contents are already in the database
        public bool IsRefreshed { get; private set; }

        public GameAddedEvent(Game game, bool isRefreshed = false)
        {
            Game = game;
            IsRefreshed = isRefreshed;
        }
    }
}
