using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class SameContentsImportSpecification : IImportDecisionEngineSpecification
    {
        private readonly SameEpisodesSpecification _sameContentsSpecification;
        private readonly Logger _logger;

        public SameContentsImportSpecification(SameEpisodesSpecification sameContentsSpecification, Logger logger)
        {
            _sameContentsSpecification = sameContentsSpecification;
            _logger = logger;
        }

        public RejectionType Type => RejectionType.Permanent;

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (_sameContentsSpecification.IsSatisfiedBy(localContent.Contents))
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("Content file on disk contains more contents than this file contains");
            return ImportSpecDecision.Reject(ImportRejectionReason.ExistingFileHasMoreContents, "Episode file on disk contains more episodes than this file contains");
        }
    }
}
