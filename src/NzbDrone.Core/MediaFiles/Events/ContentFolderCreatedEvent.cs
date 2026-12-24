using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ContentFolderCreatedEvent : IEvent
    {
        public Game Game { get; private set; }
        public ContentFile ContentFile { get; private set; }
        public string GameFolder { get; set; }
        public string PortFolder { get; set; }
        public string ContentFolder { get; set; }

        public ContentFolderCreatedEvent(Game game, ContentFile contentFile)
        {
            Game = game;
            ContentFile = contentFile;
        }
    }
}
