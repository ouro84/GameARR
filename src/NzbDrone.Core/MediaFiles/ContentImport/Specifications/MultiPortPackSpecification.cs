using System.Linq;
using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class MultiPortPackSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MultiPortPackSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (localContent.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var isMultiPortPack = (localContent.DownloadClientContentInfo?.IsMultiPort ?? false) ||
                                    (localContent.FolderContentInfo?.IsMultiPort ?? false);

            if (!isMultiPortPack)
            {
                return ImportSpecDecision.Accept();
            }

            if (!HasOwnPort(localContent.FileContentInfo))
            {
                _logger.Debug("File in multi-port pack has no platform id of its own, unable to tell which port it belongs to");

                return ImportSpecDecision.Reject(ImportRejectionReason.MultiPort, "Unable to determine season of file in multi-season pack. Review file name or manually import");
            }

            return ImportSpecDecision.Accept();
        }

        private static bool HasOwnPort(ParsedContentInfo fileContentInfo)
        {
            return fileContentInfo != null && fileContentInfo.PlatformIds.Any() && !fileContentInfo.HasDefaultPlatform;
        }
    }
}
