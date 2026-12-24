using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ContentImportedEvent : IEvent
    {
        public LocalContent ContentInfo { get; private set; }
        public ContentFile ImportedContent { get; private set; }
        public List<DeletedContentFile> OldFiles { get; private set; }
        public bool NewDownload { get; private set; }
        public DownloadClientItemClientInfo DownloadClientInfo { get; set; }
        public string DownloadId { get; private set; }

        public ContentImportedEvent(LocalContent contentInfo, ContentFile importedContent, List<DeletedContentFile> oldFiles, bool newDownload, DownloadClientItem downloadClientItem)
        {
            ContentInfo = contentInfo;
            ImportedContent = importedContent;
            OldFiles = oldFiles;
            NewDownload = newDownload;

            if (downloadClientItem != null)
            {
                DownloadClientInfo = downloadClientItem.DownloadClientInfo;
                DownloadId = downloadClientItem.DownloadId;
            }
        }
    }
}
