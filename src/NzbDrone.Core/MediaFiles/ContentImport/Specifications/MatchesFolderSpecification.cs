using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class MatchesFolderSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly IParsingService _parsingService;

        public MatchesFolderSpecification(IParsingService parsingService, Logger logger)
        {
            _logger = logger;
            _parsingService = parsingService;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (localContent.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var fileInfo = localContent.FileContentInfo;
            var folderInfo = localContent.FolderContentInfo;

            if (folderInfo == null)
            {
                _logger.Debug("No folder ParsedContentInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (fileInfo == null)
            {
                _logger.Debug("No file ParsedContentInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            var folderContents = _parsingService.GetContents(folderInfo, localContent.Game, true);
            var fileContents = _parsingService.GetContents(fileInfo, localContent.Game, true);

            if (folderContents.Empty())
            {
                _logger.Debug("No content numbers in folder ParsedContentInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            var unexpected = fileContents.Where(e => folderContents.All(o => o.Id != e.Id)).ToList();

            if (unexpected.Any())
            {
                _logger.Debug("Unexpected content(s) in file: {0}", FormatContent(unexpected));

                if (unexpected.Count == 1)
                {
                    return ImportSpecDecision.Reject(ImportRejectionReason.ContentUnexpected, "Content {0} was unexpected considering the {1} folder name", FormatContent(unexpected), folderInfo.ReleaseTitle);
                }

                return ImportSpecDecision.Reject(ImportRejectionReason.ContentUnexpected, "Contents {0} were unexpected considering the {1} folder name", FormatContent(unexpected), folderInfo.ReleaseTitle);
            }

            return ImportSpecDecision.Accept();
        }

        private string FormatContent(List<Content> contents)
        {
            return string.Join(", ", contents.Select(e => $"{e.PlatformId}x{e.ContentNumber:00}"));
        }
    }
}
