using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ContentFileDeletedEvent : IEvent
    {
        public ContentFile ContentFile { get; private set; }
        public DeleteMediaFileReason Reason { get; private set; }

        public ContentFileDeletedEvent(ContentFile contentFile, DeleteMediaFileReason reason)
        {
            ContentFile = contentFile;
            Reason = reason;
        }
    }
}
