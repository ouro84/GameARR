using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class EpisodeRequestedSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public EpisodeRequestedSpecification(Logger logger)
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

            var criteriaEpisodes = information.SearchCriteria.Episodes.Select(v => v.Id).ToList();
            var remoteContents = remoteContent.Contents.Select(v => v.Id).ToList();

            if (!criteriaEpisodes.Intersect(remoteContents).Any())
            {
                _logger.Debug("Release rejected since the episode wasn't requested: {0}", remoteContent.ParsedContentInfo);

                if (remoteContents.Any())
                {
                    var episodes = remoteContent.Contents.OrderBy(v => v.PlatformId).ThenBy(v => v.ContentNumber).ToList();

                    if (episodes.Count > 1)
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongEpisode, $"Episode wasn't requested: {episodes.First().PlatformId}x{episodes.First().ContentNumber}-{episodes.Last().ContentNumber}");
                    }
                    else
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongEpisode, $"Episode wasn't requested: {episodes.First().PlatformId}x{episodes.First().ContentNumber}");
                    }
                }
                else
                {
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongEpisode, "Episode wasn't requested");
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
