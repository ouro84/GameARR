using System.Linq;
using NLog;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Queue;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class QueueSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IQueueService _queueService;
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly Logger _logger;

        public QueueSpecification(IQueueService queueService, IUpgradableSpecification upgradableSpecification, Logger logger)
        {
            _queueService = queueService;
            _upgradableSpecification = upgradableSpecification;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            var queue = _queueService.GetQueue();
            var matchingContent = queue.Where(q => q.RemoteContent?.Game != null &&
                                                   q.RemoteContent.Game.Id == subject.Game.Id &&
                                                   q.RemoteContent.Contents.Select(e => e.Id).Intersect(subject.Contents.Select(e => e.Id)).Any())
                                       .ToList();

            foreach (var queueItem in matchingContent)
            {
                // To avoid a race make sure it's not FailedPending (failed awaiting removal/search).
                // Failed items (already searching for a replacement) won't be part of the queue since
                // it's a copy, of the tracked download, not a reference.

                if (queueItem.TrackedDownloadState == TrackedDownloadState.FailedPending)
                {
                    continue;
                }

                var queued = queueItem.RemoteContent.ParsedContentInfo.Criteria;

                _logger.Debug("Checking if release is preferred to queued release. Queued: {0}", queued);

                switch (_upgradableSpecification.IsUpgradable(subject.Platform.PreferenceProfile, queued, subject.ParsedContentInfo.Criteria))
                {
                    case UpgradeableRejectReason.CutoffMet:
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.QueueCutoffMet, "Release in queue cannot be improved: {0}", queued);

                    case UpgradeableRejectReason.UnknownCriteria:
                    case UpgradeableRejectReason.HigherPreference:
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.QueueHigherPreference, "Release in queue is of equal or higher preference: {0}", queued);

                    case UpgradeableRejectReason.UpgradesNotAllowed:
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.QueueUpgradesNotAllowed, "Release in queue and the Preference Profile of {0} does not allow upgrades", subject.Platform.Name);
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
