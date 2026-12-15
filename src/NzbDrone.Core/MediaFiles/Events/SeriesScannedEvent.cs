using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class SeriesScannedEvent : IEvent
    {
        public Game Series { get; private set; }

        public SeriesScannedEvent(Game series)
        {
            Series = series;
        }
    }
}
