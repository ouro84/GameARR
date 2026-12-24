using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public class DownloadCompletedEvent : IEvent
    {
        public TrackedDownload TrackedDownload { get; private set; }
        public Game Game { get; private set; }
        public List<Content> Contents { get; private set; }
        public List<ContentFile> ContentFiles { get; private set; }
        public GrabbedReleaseInfo Release { get; private set; }

        public DownloadCompletedEvent(TrackedDownload trackedDownload, Game game, List<Content> contents, List<ContentFile> contentFiles, GrabbedReleaseInfo release)
        {
            TrackedDownload = trackedDownload;
            Game = game;
            Contents = contents;
            ContentFiles = contentFiles;
            Release = release;
        }
    }
}
