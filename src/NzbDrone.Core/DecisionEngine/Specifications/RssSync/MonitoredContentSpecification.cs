using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class MonitoredContentSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MonitoredContentSpecification(Logger logger)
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
                return DownloadSpecDecision.Reject(DownloadRejectionReason.GameNotMonitored, "Game is not monitored");
            }

            if (subject.Contents.All(content => content.Monitored))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Content is not monitored. Rejecting");
            return DownloadSpecDecision.Reject(DownloadRejectionReason.ContentNotMonitored, "Content is not monitored");
        }
    }
}
