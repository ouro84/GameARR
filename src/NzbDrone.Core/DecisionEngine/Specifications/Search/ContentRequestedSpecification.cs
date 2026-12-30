using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class ContentRequestedSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public ContentRequestedSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteContent remoteContent, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var criteriaContents = information.SearchCriteria.Contents.Select(v => v.Id).ToList();
            var remoteContents = remoteContent.Contents.Select(v => v.Id).ToList();

            if (!criteriaContents.Intersect(remoteContents).Any())
            {
                _logger.Debug("Release rejected since the content wasn't requested: {0}", remoteContent.ParsedContentInfo);

                var message = remoteContent.Platform != null
                    ? $"Not requested: release is for {remoteContent.Platform.Name}"
                    : "Content wasn't requested";

                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongContent, message);
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
