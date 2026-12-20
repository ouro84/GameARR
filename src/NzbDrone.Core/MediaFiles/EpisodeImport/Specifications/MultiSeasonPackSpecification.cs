using System.Linq;
using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.EpisodeImport.Specifications
{
    public class MultiSeasonPackSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MultiSeasonPackSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalEpisode localEpisode, DownloadClientItem downloadClientItem)
        {
            if (localEpisode.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var isMultiSeasonPack = (localEpisode.DownloadClientEpisodeInfo?.IsMultiSeason ?? false) ||
                                    (localEpisode.FolderEpisodeInfo?.IsMultiSeason ?? false);

            if (!isMultiSeasonPack)
            {
                return ImportSpecDecision.Accept();
            }

            if (!HasOwnSeason(localEpisode.FileEpisodeInfo))
            {
                _logger.Debug("File in multi-season pack has no season number of its own, unable to tell which season it belongs to");

                return ImportSpecDecision.Reject(ImportRejectionReason.MultiSeason, "Unable to determine season of file in multi-season pack. Review file name or manually import");
            }

            return ImportSpecDecision.Accept();
        }

        private static bool HasOwnSeason(ParsedEpisodeInfo fileEpisodeInfo)
        {
            return fileEpisodeInfo != null && fileEpisodeInfo.SeasonNumbers.Any() && !fileEpisodeInfo.IsMiniSeries;
        }
    }
}
