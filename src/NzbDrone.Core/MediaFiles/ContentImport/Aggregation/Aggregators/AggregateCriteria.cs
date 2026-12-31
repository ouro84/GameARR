using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators
{
    public class AggregateCriteria : IAggregateLocalContent
    {
        private readonly IPlatformService _platformService;
        private readonly IDiskElementService _diskElementService;

        public AggregateCriteria(IPlatformService platformService, IDiskElementService diskElementService)
        {
            _platformService = platformService;
            _diskElementService = diskElementService;
        }

        // After the grabbed release and the Contents
        public int Order => 3;

        public LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            var criteria = FindReleaseCriteria(localContent);

            localContent.Criteria = criteria == null ? null : new ReleaseCriteria
            {
                Languages = criteria.Languages,
                IsMultiLanguage = criteria.IsMultiLanguage,
                Regions = criteria.Regions,
                Formats = criteria.Formats.Any() ? criteria.Formats : ReadFormatFromDisk(localContent),
                IsVerifiedDump = criteria.IsVerifiedDump
            };

            return localContent;
        }

        private static ReleaseCriteria FindReleaseCriteria(LocalContent localContent)
        {
            if (localContent.Release?.Criteria != null)
            {
                return localContent.Release.Criteria;
            }

            // A file already in the library: the names on disk are those of the user
            if (!localContent.SceneSource)
            {
                return null;
            }

            if (localContent.DownloadClientContentInfo != null)
            {
                return localContent.DownloadClientContentInfo.Criteria;
            }

            // Outside a download, only a name that gives a criterion is taken for the name of a release
            return new[] { localContent.FolderContentInfo, localContent.FileContentInfo }
                .Select(c => c?.Criteria)
                .FirstOrDefault(c => c is { IsEmpty: false });
        }

        private List<string> ReadFormatFromDisk(LocalContent localContent)
        {
            if (localContent.Contents.Empty())
            {
                return [];
            }

            var platform = _platformService.GetById(localContent.PlatformId);
            var format = _diskElementService.Find(localContent.Path, platform.Key).Format;

            return format == null ? [] : [format];
        }
    }
}
