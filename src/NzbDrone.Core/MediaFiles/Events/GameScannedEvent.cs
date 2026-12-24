using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class GameScannedEvent : IEvent
    {
        public Game Game { get; private set; }

        public GameScannedEvent(Game game)
        {
            Game = game;
        }
    }
}
