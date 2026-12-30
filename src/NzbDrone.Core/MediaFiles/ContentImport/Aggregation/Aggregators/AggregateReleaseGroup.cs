using System.Linq;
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
            // The files of a game rarely carry a group, the name of the download does
            localContent.ReleaseGroup = new[] { localContent.DownloadClientContentInfo, localContent.FolderContentInfo, localContent.FileContentInfo }
                .Select(c => c?.ReleaseGroup)
                .FirstOrDefault(g => g.IsNotNullOrWhiteSpace());

            return localContent;
        }
    }
}
