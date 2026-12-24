using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators
{
    public class AggregateReleaseHash : IAggregateLocalContent
    {
        public int Order => 1;

        public LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            var releaseHash = GetReleaseHash(localContent.FileContentInfo);

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localContent.DownloadClientContentInfo);
            }

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localContent.FolderContentInfo);
            }

            localContent.ReleaseHash = releaseHash;

            return localContent;
        }

        private string GetReleaseHash(ParsedContentInfo contentInfo)
        {
            // ReleaseHash doesn't make sense for a FullPort, since hashes should be specific to a file
            if (contentInfo == null || contentInfo.FullPort)
            {
                return null;
            }

            return contentInfo.ReleaseHash;
        }
    }
}
