using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class AllowedByPreferenceProfileSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public AllowedByPreferenceProfileSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            var criteria = subject.ParsedContentInfo.Criteria;
            var comparer = new ReleaseCriteriaComparer(subject.Platform.PreferenceProfile);

            _logger.Debug("Checking if report is wanted by the preference profile. {0}", criteria);

            var languages = comparer.GetUnwantedLanguages(criteria);

            if (languages.Any())
            {
                return Reject(DownloadRejectionReason.LanguageNotWanted, "Language", languages.Select(l => l.Name));
            }

            var regions = comparer.GetUnwantedRegions(criteria);

            if (regions.Any())
            {
                return Reject(DownloadRejectionReason.RegionNotWanted, "Region", regions.Select(r => r.GetName()));
            }

            var formats = comparer.GetUnwantedFormats(criteria);

            if (formats.Any())
            {
                return Reject(DownloadRejectionReason.FormatNotWanted, "Format", formats);
            }

            return DownloadSpecDecision.Accept();
        }

        private static DownloadSpecDecision Reject(DownloadRejectionReason reason, string criterion, IEnumerable<string> values)
        {
            var names = values.ToList();

            return names.Count == 1
                ? DownloadSpecDecision.Reject(reason, "{0} {1} is not wanted", criterion, names.Single())
                : DownloadSpecDecision.Reject(reason, "{0}s {1} are not wanted", criterion, names.ConcatToString());
        }
    }
}
