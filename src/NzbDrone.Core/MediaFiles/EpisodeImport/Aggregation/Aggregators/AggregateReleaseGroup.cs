using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.EpisodeImport.Aggregation.Aggregators
{
    public class AggregateReleaseGroup : IAggregateLocalEpisode
    {
        public int Order => 1;

        public LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            // Prefer ReleaseGroup from DownloadClient/Folder if they're not a season pack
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

        private string GetReleaseGroup(ParsedContentInfo contentInfo, bool skipFullSeason)
        {
            if (contentInfo == null || (contentInfo.FullPort && skipFullSeason))
            {
                return null;
            }

            return contentInfo.ReleaseGroup;
        }
    }
}
