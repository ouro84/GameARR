using System.Linq;
using NLog;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class PortMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public PortMatchSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteContent remoteContent, ReleaseDecisionInformation information)
        {
            var platformId = information.SearchCriteria switch
            {
                PortSearchCriteria port => port.PlatformId,
                SingleContentSearchCriteria content => content.PlatformId,
                _ => (int?)null
            };

            if (platformId == null || remoteContent.Contents.Any(c => c.PlatformId == platformId))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Platform {0} does not match the searched port, skipping.", remoteContent.Platform?.Name);
            return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongPort, "Wrong port");
        }
    }
}
