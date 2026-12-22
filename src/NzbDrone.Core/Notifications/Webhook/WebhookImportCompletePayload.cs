using System.Collections.Generic;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookImportCompletePayload : WebhookPayload
    {
        public WebhookGame Game { get; set; }
        public List<WebhookContent> Contents { get; set; }
        public List<WebhookContentFile> ContentFiles { get; set; }
        public string DownloadClient { get; set; }
        public string DownloadClientType { get; set; }
        public string DownloadId { get; set; }
        public WebhookGrabbedRelease Release { get; set; }
        public int FileCount => ContentFiles.Count;
        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }
    }
}
