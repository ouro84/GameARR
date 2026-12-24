using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ContentFileAddedEvent : IEvent
    {
        public ContentFile ContentFile { get; private set; }

        public ContentFileAddedEvent(ContentFile contentFile)
        {
            ContentFile = contentFile;
        }
    }
}
