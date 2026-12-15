using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaCover
{
    public class MediaCoversUpdatedEvent : IEvent
    {
        public Game Series { get; set; }
        public bool Updated { get; set; }

        public MediaCoversUpdatedEvent(Game series, bool updated)
        {
            Series = series;
            Updated = updated;
        }
    }
}
