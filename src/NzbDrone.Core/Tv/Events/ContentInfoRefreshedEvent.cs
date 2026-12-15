using System.Collections.Generic;
using System.Collections.ObjectModel;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class ContentInfoRefreshedEvent : IEvent
    {
        public Series Series { get; set; }
        public ReadOnlyCollection<Content> Added { get; private set; }
        public ReadOnlyCollection<Content> Updated { get; private set; }
        public ReadOnlyCollection<Content> Removed { get; private set; }

        public ContentInfoRefreshedEvent(Series series, IList<Content> added, IList<Content> updated, IList<Content> removed)
        {
            Series = series;
            Added = new ReadOnlyCollection<Content>(added);
            Updated = new ReadOnlyCollection<Content>(updated);
            Removed = new ReadOnlyCollection<Content>(removed);
        }
    }
}
