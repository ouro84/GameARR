using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookRenamedContentFile : WebhookContentFile
    {
        public WebhookRenamedContentFile(RenamedContentFile renamedContent, string path)
            : base(renamedContent.ContentFile, path)
        {
            PreviousRelativePath = renamedContent.PreviousRelativePath;
            PreviousPath = renamedContent.PreviousPath;
        }

        public string PreviousRelativePath { get; set; }
        public string PreviousPath { get; set; }
    }
}
