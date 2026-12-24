using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.EpisodeImport.Aggregation.Aggregators
{
    public class AggregateReleaseInfo : IAggregateLocalEpisode
    {
        public int Order => 1;

        private readonly IHistoryService _historyService;

        public AggregateReleaseInfo(IHistoryService historyService)
        {
            _historyService = historyService;
        }

        public LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (downloadClientItem == null)
            {
                return localContent;
            }

            var grabbedHistories = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                .Where(h => h.EventType == ContentHistoryEventType.Grabbed)
                .ToList();

            if (grabbedHistories.Empty())
            {
                return localContent;
            }

            localContent.Release = new GrabbedReleaseInfo(grabbedHistories);

            return localContent;
        }
    }
}
