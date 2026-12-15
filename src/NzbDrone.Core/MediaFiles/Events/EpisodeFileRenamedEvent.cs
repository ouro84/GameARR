using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class EpisodeFileRenamedEvent : IEvent
    {
        public Game Series { get; private set; }
        public EpisodeFile EpisodeFile { get; private set; }
        public string OriginalPath { get; private set; }

        public EpisodeFileRenamedEvent(Game series, EpisodeFile episodeFile, string originalPath)
        {
            Series = series;
            EpisodeFile = episodeFile;
            OriginalPath = originalPath;
        }
    }
}
