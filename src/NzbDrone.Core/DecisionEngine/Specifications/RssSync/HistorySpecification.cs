using System;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class HistorySpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IHistoryService _historyService;
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public HistorySpecification(IHistoryService historyService,
                                    IUpgradableSpecification upgradableSpecification,
                                    IConfigService configService,
                                    Logger logger)
        {
            _historyService = historyService;
            _upgradableSpecification = upgradableSpecification;
            _configService = configService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Database;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria != null)
            {
                _logger.Debug("Skipping history check during search");
                return DownloadSpecDecision.Accept();
            }

            var cdhEnabled = _configService.EnableCompletedDownloadHandling;

            _logger.Debug("Performing history status check on report");

            foreach (var content in subject.Contents)
            {
                _logger.Debug("Checking current status of content [{0}] in history", content.Id);
                var mostRecent = _historyService.MostRecentForContent(content.Id);

                if (mostRecent != null && mostRecent.EventType == ContentHistoryEventType.Grabbed)
                {
                    var recent = mostRecent.Date.After(DateTime.UtcNow.AddHours(-12));

                    if (!recent && cdhEnabled)
                    {
                        continue;
                    }

                    var rejectionSubject = recent ? "Recent" : "CDH is disabled and";

                    switch (_upgradableSpecification.IsUpgradable(subject.Platform.PreferenceProfile, mostRecent.Criteria, subject.ParsedContentInfo.Criteria))
                    {
                        case UpgradeableRejectReason.CutoffMet:
                            var reason = recent ? DownloadRejectionReason.HistoryRecentCutoffMet : DownloadRejectionReason.HistoryCdhDisabledCutoffMet;

                            return DownloadSpecDecision.Reject(reason, "{0} grab event in history cannot be improved: {1}", rejectionSubject, mostRecent.Criteria);

                        case UpgradeableRejectReason.UnknownCriteria:
                        case UpgradeableRejectReason.HigherPreference:
                            return DownloadSpecDecision.Reject(DownloadRejectionReason.HistoryHigherPreference, "{0} grab event in history is of equal or higher preference: {1}", rejectionSubject, mostRecent.Criteria);

                        case UpgradeableRejectReason.UpgradesNotAllowed:
                            return DownloadSpecDecision.Reject(DownloadRejectionReason.HistoryUpgradesNotAllowed, "{0} grab event in history and the Preference Profile of {1} does not allow upgrades", rejectionSubject, subject.Platform.Name);
                    }
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
