using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators
{
    public class AggregateReleaseGroup : IAggregateLocalContent
    {
        public int Order => 1;

        public LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            // Prefer ReleaseGroup from DownloadClient/Folder if they're not a port pack
            var releaseGroup = GetReleaseGroup(localContent.DownloadClientContentInfo, true);

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localContent.FolderContentInfo, true);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localContent.FileContentInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localContent.DownloadClientContentInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localContent.FolderContentInfo, false);
            }

            localContent.ReleaseGroup = releaseGroup;

            return localContent;
        }

        private string GetReleaseGroup(ParsedContentInfo contentInfo, bool skipFullPort)
        {
            if (contentInfo == null || (contentInfo.FullPort && skipFullPort))
            {
                return null;
            }

            return contentInfo.ReleaseGroup;
        }
    }
}
