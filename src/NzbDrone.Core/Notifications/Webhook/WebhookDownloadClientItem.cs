using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookDownloadClientItem
    {
        public WebhookDownloadClientItem()
        {
        }

        public WebhookDownloadClientItem(ReleaseCriteria criteria, DownloadClientItem downloadClientItem)
        {
            Criteria = criteria;
            Title = downloadClientItem.Title;
            Size = downloadClientItem.TotalSize;
        }

        public ReleaseCriteria Criteria { get; set; }
        public string Title { get; set; }
        public string Indexer { get; set; }
        public long Size { get; set; }
    }
}
