using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class AlreadyImportedSpecification : IImportDecisionEngineSpecification
    {
        private readonly IHistoryService _historyService;
        private readonly Logger _logger;

        public AlreadyImportedSpecification(IHistoryService historyService,
                                            Logger logger)
        {
            _historyService = historyService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Database;

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (downloadClientItem == null)
            {
                _logger.Debug("No download client information is available, skipping");
                return ImportSpecDecision.Accept();
            }

            foreach (var content in localContent.Contents)
            {
                if (!content.HasFile)
                {
                    _logger.Debug("Skipping already imported check for content without file");
                    continue;
                }

                var contentHistory = _historyService.FindByContentId(content.Id);
                var lastImported = contentHistory.FirstOrDefault(h =>
                    h.DownloadId == downloadClientItem.DownloadId &&
                    h.EventType == ContentHistoryEventType.DownloadFolderImported);
                var lastGrabbed = contentHistory.FirstOrDefault(h =>
                    h.DownloadId == downloadClientItem.DownloadId && h.EventType == ContentHistoryEventType.Grabbed);

                if (lastImported == null)
                {
                    _logger.Trace("Content file has not been imported");
                    continue;
                }

                if (lastGrabbed != null)
                {
                    // If the release was grabbed again after importing don't reject it
                    if (lastGrabbed.Date.After(lastImported.Date))
                    {
                        _logger.Trace("Content file was grabbed again after importing");
                        continue;
                    }

                    // If the release was imported after the last grab reject it
                    if (lastImported.Date.After(lastGrabbed.Date))
                    {
                        _logger.Debug("Content file previously imported at {0}", lastImported.Date);
                        return ImportSpecDecision.Reject(ImportRejectionReason.ContentAlreadyImported, "Episode file already imported at {0}", lastImported.Date.ToLocalTime());
                    }
                }
                else
                {
                    _logger.Debug("Content file previously imported at {0}", lastImported.Date);
                    return ImportSpecDecision.Reject(ImportRejectionReason.ContentAlreadyImported, "Episode file already imported at {0}", lastImported.Date.ToLocalTime());
                }
            }

            return ImportSpecDecision.Accept();
        }
    }
}
