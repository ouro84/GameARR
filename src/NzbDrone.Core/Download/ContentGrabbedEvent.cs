using NzbDrone.Common.Messaging;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download
{
    public class ContentGrabbedEvent : IEvent
    {
        public RemoteEpisode RemoteContent { get; private set; }
        public int DownloadClientId { get; set; }
        public string DownloadClient { get; set; }
        public string DownloadClientName { get; set; }
        public string DownloadId { get; set; }

        public ContentGrabbedEvent(RemoteEpisode remoteContent)
        {
            RemoteContent = remoteContent;
        }
    }
}
