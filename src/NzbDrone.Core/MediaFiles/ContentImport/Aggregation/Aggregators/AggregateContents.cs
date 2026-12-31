using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators
{
    public class AggregateContents : IAggregateLocalContent
    {
        // After AggregateReleaseInfo
        public int Order => 2;

        private readonly IParsingService _parsingService;
        private readonly IContentService _contentService;

        public AggregateContents(IParsingService parsingService, IContentService contentService)
        {
            _parsingService = parsingService;
            _contentService = contentService;
        }

        public LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            // The name of an element of the library does not say its platform: its folder does
            if (localContent.ExistingFile && localContent.Contents.Any())
            {
                return localContent;
            }

            localContent.Contents = GetContents(localContent);

            return localContent;
        }

        // The download, then its folder, carry the release name; a file often has a name of its own.
        // The name of a PC release does not say its platform: the grab does.
        private List<Content> GetContents(LocalContent localContent)
        {
            var contents = new[] { localContent.DownloadClientContentInfo, localContent.FolderContentInfo, localContent.FileContentInfo }
                .Where(info => info != null)
                .Select(info => _parsingService.GetContents(info, localContent.Game))
                .FirstOrDefault(c => c.Any());

            if (contents != null)
            {
                return contents;
            }

            var grabbedContentIds = localContent.Release?.ContentIds;

            return grabbedContentIds == null || grabbedContentIds.Empty()
                ? new List<Content>()
                : _contentService.GetContents(grabbedContentIds);
        }
    }
}
