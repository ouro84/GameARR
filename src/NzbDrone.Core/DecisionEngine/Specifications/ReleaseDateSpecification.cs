using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Releases;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class ReleaseDateSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly IReleaseProfileService _releaseProfileService;
        private readonly ITermMatcherService _termMatcherService;

        public ReleaseDateSpecification(ITermMatcherService termMatcherService, IReleaseProfileService releaseProfileService, Logger logger)
        {
            _logger = logger;
            _releaseProfileService = releaseProfileService;
            _termMatcherService = termMatcherService;
        }

        public SpecificationPriority Priority => SpecificationPriority.Database;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            _logger.Debug("Checking if release meets release date restrictions: {0}", subject);

            var releaseProfiles = _releaseProfileService.EnabledForTags(subject.Game.Tags, subject.Release.IndexerId);

            if (releaseProfiles.Empty())
            {
                _logger.Debug("No Release Profile, accepting");
                return DownloadSpecDecision.Accept();
            }

            var bestProfile = releaseProfiles
                .OrderByDescending(p => p.AirDateRestriction ? 1 : 0)
                .ThenByDescending(p => p.AirDateGracePeriod)
                .First();

            if (!bestProfile.AirDateRestriction)
            {
                _logger.Debug("Release Profile does not prevent grabbing before release date, accepting");
                return DownloadSpecDecision.Accept();
            }

            var publishDate = subject.Release.PublishDate;
            var gracePeriod = bestProfile.AirDateGracePeriod;

            foreach (var content in subject.Contents)
            {
                var releaseDate = content.ReleaseDate;

                if (!releaseDate.HasValue)
                {
                    _logger.Debug("No release date available, rejecting");
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.BeforeReleaseDate, "No release date available");
                }

                var earliestPublishDate = releaseDate.Value.AddHours(gracePeriod);

                if (publishDate < earliestPublishDate)
                {
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.BeforeReleaseDate, "Published {0}, before {1} (release date {2}, grace period {3} hours)", publishDate, earliestPublishDate, releaseDate, gracePeriod);
                }
            }

            _logger.Debug("All contents within release date limitations, allowing");
            return DownloadSpecDecision.Accept();
        }
    }
}
