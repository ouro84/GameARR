using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class SplitContentSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SplitContentSpecification(Logger logger)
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
                _logger.Debug("Single content split into multiple files");
                return ImportSpecDecision.Reject(ImportRejectionReason.SplitContent, "Single content split into multiple files");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
