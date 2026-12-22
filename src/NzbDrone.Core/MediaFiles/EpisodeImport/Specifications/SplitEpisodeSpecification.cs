using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.EpisodeImport.Specifications
{
    public class SplitEpisodeSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SplitEpisodeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (localContent.FileContentInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localContent.FileContentInfo.IsSplitContent)
            {
                _logger.Debug("Single episode split into multiple files");
                return ImportSpecDecision.Reject(ImportRejectionReason.SplitEpisode, "Single episode split into multiple files");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
