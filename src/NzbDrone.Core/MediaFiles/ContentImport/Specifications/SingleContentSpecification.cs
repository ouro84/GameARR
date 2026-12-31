using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    // One element on disk is one Content (ADR 0007)
    public class SingleContentSpecification : IImportDecisionEngineSpecification
    {
        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            return localContent.Contents.Count > 1
                ? ImportSpecDecision.Reject(ImportRejectionReason.MultipleContents, "A file or a folder can only hold one content")
                : ImportSpecDecision.Accept();
        }
    }
}
