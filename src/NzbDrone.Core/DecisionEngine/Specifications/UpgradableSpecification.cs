using NLog;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public interface IUpgradableSpecification
    {
        UpgradeableRejectReason IsUpgradable(PreferenceProfile profile, ReleaseCriteria current, ReleaseCriteria candidate);
        bool CutoffNotMet(PreferenceProfile profile, ReleaseCriteria current);
    }

    public class UpgradableSpecification : IUpgradableSpecification
    {
        private readonly Logger _logger;

        public UpgradableSpecification(Logger logger)
        {
            _logger = logger;
        }

        public UpgradeableRejectReason IsUpgradable(PreferenceProfile profile, ReleaseCriteria current, ReleaseCriteria candidate)
        {
            var comparer = new ReleaseCriteriaComparer(profile);

            // Nothing tells whether the candidate is better, only the user can decide
            if (current == null)
            {
                _logger.Debug("The release of the existing item is unknown, skipping. New: {0}", candidate);
                return UpgradeableRejectReason.UnknownCriteria;
            }

            if (comparer.MeetsCutoff(current))
            {
                _logger.Debug("Existing item is good enough for the profile, skipping. Existing: {0}. New: {1}", current, candidate);
                return UpgradeableRejectReason.CutoffMet;
            }

            if (comparer.Compare(candidate, current) <= 0)
            {
                _logger.Debug("Existing item is of equal or higher preference, skipping. Existing: {0}. New: {1}", current, candidate);
                return UpgradeableRejectReason.HigherPreference;
            }

            if (!profile.UpgradeAllowed)
            {
                _logger.Debug("Preference profile does not allow upgrading, skipping. Existing: {0}. New: {1}", current, candidate);
                return UpgradeableRejectReason.UpgradesNotAllowed;
            }

            _logger.Debug("New item is preferred. Existing: {0}. New: {1}", current, candidate);
            return UpgradeableRejectReason.None;
        }

        // Whether GameARR still looks for something better
        public bool CutoffNotMet(PreferenceProfile profile, ReleaseCriteria current)
        {
            return profile.UpgradeAllowed && current != null && !new ReleaseCriteriaComparer(profile).MeetsCutoff(current);
        }
    }
}
