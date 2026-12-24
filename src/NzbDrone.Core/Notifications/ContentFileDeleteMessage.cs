using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public class ContentFileDeleteMessage
    {
        public string Message { get; set; }
        public Game Game { get; set; }
        public ContentFile ContentFile { get; set; }

        public DeleteMediaFileReason Reason { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
