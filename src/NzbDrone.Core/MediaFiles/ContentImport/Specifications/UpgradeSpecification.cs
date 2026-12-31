using System.Linq;
using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class UpgradeSpecification : IImportDecisionEngineSpecification
    {
        private readonly IPlatformService _platformService;
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly Logger _logger;

        public UpgradeSpecification(IPlatformService platformService,
                                    IUpgradableSpecification upgradableSpecification,
                                    Logger logger)
        {
            _platformService = platformService;
            _upgradableSpecification = upgradableSpecification;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            foreach (var content in localContent.Contents.Where(e => e.ContentFileId > 0))
            {
                var contentFile = content.ContentFile.Value;

                if (contentFile == null)
                {
                    _logger.Trace("Unable to get content file details from the DB. ContentId: {0} ContentFileId: {1}", content.Id, content.ContentFileId);
                    continue;
                }

                var profile = _platformService.GetById(content.PlatformId).PreferenceProfile;
                var reason = IsUpgradable(profile, contentFile.Criteria, localContent);

                if (reason == UpgradeableRejectReason.None)
                {
                    continue;
                }

                _logger.Debug("This file isn't an upgrade for all contents. Existing: {0}. New: {1}. Skipping {2}", contentFile.Criteria, localContent.Criteria, localContent.Path);

                return reason switch
                {
                    UpgradeableRejectReason.UnknownCriteria => ImportSpecDecision.Reject(ImportRejectionReason.ExistingFileUnknownCriteria, "Existing content file(s) come from an unknown release"),
                    UpgradeableRejectReason.UpgradesNotAllowed => ImportSpecDecision.Reject(ImportRejectionReason.UpgradesNotAllowed, "Preference Profile does not allow upgrades for existing content file(s)"),
                    _ => ImportSpecDecision.Reject(ImportRejectionReason.NotPreferred, "Not an upgrade for existing content file(s). Existing: {0}. New: {1}.", contentFile.Criteria, localContent.Criteria?.ToString() ?? "Unknown")
                };
            }

            return ImportSpecDecision.Accept();
        }

        private UpgradeableRejectReason IsUpgradable(PreferenceProfile profile, ReleaseCriteria current, LocalContent localContent)
        {
            // The user picked this release knowing the existing file: only a worse one is held back
            if (localContent.Release?.ReleaseSource == ReleaseSourceType.InteractiveSearch)
            {
                return new ReleaseCriteriaComparer(profile).Compare(localContent.Criteria, current) < 0
                    ? UpgradeableRejectReason.HigherPreference
                    : UpgradeableRejectReason.None;
            }

            return _upgradableSpecification.IsUpgradable(profile, current, localContent.Criteria);
        }
    }
}
