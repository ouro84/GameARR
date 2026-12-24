using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class MonitoredEpisodeSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MonitoredEpisodeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria is { MonitoredContentsOnly: false })
            {
                _logger.Debug("Skipping monitored check during search");
                return DownloadSpecDecision.Accept();
            }

            if (!subject.Game.Monitored)
            {
                _logger.Debug("{0} is present in the DB but not tracked. Rejecting", subject.Game);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.SeriesNotMonitored, "Series is not monitored");
            }

            var monitoredCount = subject.Contents.Count(episode => episode.Monitored);
            if (monitoredCount == subject.Contents.Count)
            {
                return DownloadSpecDecision.Accept();
            }

            if (subject.Contents.Count == 1)
            {
                _logger.Debug("Episode is not monitored. Rejecting", monitoredCount, subject.Contents.Count);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.EpisodeNotMonitored, "Episode is not monitored");
            }

            if (monitoredCount == 0)
            {
                _logger.Debug("No episodes in the release are monitored. Rejecting", monitoredCount, subject.Contents.Count);
            }
            else
            {
                _logger.Debug("Only {0}/{1} episodes in the release are monitored. Rejecting", monitoredCount, subject.Contents.Count);
            }

            return DownloadSpecDecision.Reject(DownloadRejectionReason.EpisodeNotMonitored, "One or more episodes is not monitored");
        }
    }
}
