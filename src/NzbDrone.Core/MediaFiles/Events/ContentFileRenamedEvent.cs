using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ContentFileRenamedEvent : IEvent
    {
        public Game Game { get; private set; }
        public ContentFile ContentFile { get; private set; }
        public string OriginalPath { get; private set; }

        public ContentFileRenamedEvent(Game game, ContentFile contentFile, string originalPath)
        {
            Game = game;
            ContentFile = contentFile;
            OriginalPath = originalPath;
        }
    }
}
