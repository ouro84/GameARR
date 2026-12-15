using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameEditedEvent : IEvent
    {
        public Game Series { get; private set; }
        public Game OldSeries { get; private set; }
        public bool EpisodesChanged { get; private set; }

        public GameEditedEvent(Game series, Game oldSeries, bool episodesChanged = false)
        {
            Series = series;
            OldSeries = oldSeries;
            EpisodesChanged = episodesChanged;
        }
    }
}
