using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    // The game would go to the disk that holds the mount point, or nowhere
    public class PlatformFolderSpecification : IImportDecisionEngineSpecification
    {
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public PlatformFolderSpecification(IPlatformPathService platformPathService, Logger logger)
        {
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            var reason = _platformPathService.FindUnusableReason(localContent.PlatformId);

            if (reason == null)
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("{0}. Skipping {1}", reason, localContent.Path);

            return ImportSpecDecision.Reject(ImportRejectionReason.PlatformFolderUnusable, "{0}", reason);
        }
    }
}
