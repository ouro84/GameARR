using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class FullPortSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public FullPortSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (localContent.FileContentInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localContent.FileContentInfo.FullPort)
            {
                _logger.Debug("Single content file detected as containing all contents in the port due to no content parsed from the file name.");
                return ImportSpecDecision.Reject(ImportRejectionReason.FullPort, "Single episode file contains all episodes in seasons. Review file name or manually import");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
