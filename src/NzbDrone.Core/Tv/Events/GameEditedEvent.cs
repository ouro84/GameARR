using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameEditedEvent : IEvent
    {
        public Game Game { get; private set; }
        public Game OldGame { get; private set; }
        public bool ContentsChanged { get; private set; }

        public GameEditedEvent(Game series, Game oldSeries, bool episodesChanged = false)
        {
            Game = series;
            OldGame = oldSeries;
            ContentsChanged = episodesChanged;
        }
    }
}
