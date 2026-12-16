using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameUpdatedEvent : IEvent
    {
        public Game Game { get; private set; }

        public GameUpdatedEvent(Game game)
        {
            Game = game;
        }
    }
}
