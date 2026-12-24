using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class MatchesGrabSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MatchesGrabSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (localContent.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var releaseInfo = localContent.Release;

            if (releaseInfo == null || releaseInfo.ContentIds.Empty())
            {
                return ImportSpecDecision.Accept();
            }

            var unexpected = localContent.Contents.Where(e => releaseInfo.ContentIds.All(o => o != e.Id)).ToList();

            if (unexpected.Any())
            {
                _logger.Debug("Unexpected content(s) in file: {0}", FormatContent(unexpected));

                if (unexpected.Count == 1)
                {
                    return ImportSpecDecision.Reject(ImportRejectionReason.ContentNotFoundInRelease, "Episode {0} was not found in the grabbed release: {1}", FormatContent(unexpected), releaseInfo.Title);
                }

                return ImportSpecDecision.Reject(ImportRejectionReason.ContentNotFoundInRelease, "Episodes {0} were not found in the grabbed release: {1}", FormatContent(unexpected), releaseInfo.Title);
            }

            return ImportSpecDecision.Accept();
        }

        private string FormatContent(List<Content> contents)
        {
            return string.Join(", ", contents.Select(e => $"{e.PlatformId}x{e.ContentNumber:00}"));
        }
    }
}
