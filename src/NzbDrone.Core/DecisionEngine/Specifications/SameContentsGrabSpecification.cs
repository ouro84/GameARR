using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameContentsGrabSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly SameContentsSpecification _sameContentsSpecification;
        private readonly Logger _logger;

        public SameContentsGrabSpecification(SameContentsSpecification sameContentsSpecification, Logger logger)
        {
            _sameContentsSpecification = sameContentsSpecification;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            if (_sameContentsSpecification.IsSatisfiedBy(subject.Contents))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Content file on disk holds more contents than this release");
            return DownloadSpecDecision.Reject(DownloadRejectionReason.ExistingFileHasMoreContents, "File on disk holds more than this release");
        }
    }
}
