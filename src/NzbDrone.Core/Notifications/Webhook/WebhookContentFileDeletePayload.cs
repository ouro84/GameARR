using System.Collections.Generic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookContentFileDeletePayload : WebhookPayload
    {
        public WebhookGame Game { get; set; }
        public List<WebhookContent> Contents { get; set; }
        public WebhookContentFile ContentFile { get; set; }
        public DeleteMediaFileReason DeleteReason { get; set; }
    }
}
