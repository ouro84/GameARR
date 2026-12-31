using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class UpgradeDiskSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly Logger _logger;

        public UpgradeDiskSpecification(IUpgradableSpecification upgradableSpecification, Logger logger)
        {
            _upgradableSpecification = upgradableSpecification;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            foreach (var file in subject.Contents.Where(c => c.ContentFileId != 0).Select(c => c.ContentFile.Value))
            {
                if (file == null)
                {
                    _logger.Debug("File is no longer available, skipping this file.");
                    continue;
                }

                _logger.Debug("Comparing file with report. Existing file is {0}.", file.Criteria);

                switch (_upgradableSpecification.IsUpgradable(subject.Platform.PreferenceProfile, file.Criteria, subject.ParsedContentInfo.Criteria))
                {
                    case UpgradeableRejectReason.UnknownCriteria:
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskUnknownCriteria, "Existing file on disk comes from an unknown release");

                    case UpgradeableRejectReason.CutoffMet:
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskCutoffMet, "Existing file on disk cannot be improved: {0}", file.Criteria);

                    case UpgradeableRejectReason.HigherPreference:
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskHigherPreference, "Existing file on disk is of equal or higher preference: {0}", file.Criteria);

                    case UpgradeableRejectReason.UpgradesNotAllowed:
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskUpgradesNotAllowed, "Existing file on disk and the Preference Profile of {0} does not allow upgrades", subject.Platform.Name);
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
