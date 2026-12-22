using System.Collections.Generic;
using System.IO;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.EpisodeImport.Aggregation.Aggregators
{
    public class AggregateEpisodes : IAggregateLocalEpisode
    {
        public int Order => 1;

        private readonly IParsingService _parsingService;

        public AggregateEpisodes(IParsingService parsingService)
        {
            _parsingService = parsingService;
        }

        public LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            localContent.Contents = GetEpisodes(localContent);

            return localContent;
        }

        private ParsedContentInfo GetBestContentInfo(LocalContent localContent)
        {
            var parsedContentInfo = localContent.FileContentInfo;
            var downloadClientContentInfo = localContent.DownloadClientContentInfo;
            var folderContentInfo = localContent.FolderContentInfo;

            if (!localContent.OtherVideoFiles && !SceneChecker.IsSceneTitle(Path.GetFileNameWithoutExtension(localContent.Path)))
            {
                if (downloadClientContentInfo != null &&
                    !downloadClientContentInfo.FullPort)
                {
                    parsedContentInfo = localContent.DownloadClientContentInfo;
                }
                else if (folderContentInfo != null &&
                         !folderContentInfo.FullPort)
                {
                    parsedContentInfo = localContent.FolderContentInfo;
                }
            }

            return parsedContentInfo;
        }

        private List<Content> GetEpisodes(LocalContent localContent)
        {
            var bestContentInfoForContents = GetBestContentInfo(localContent);

            if (bestContentInfoForContents == null)
            {
                return new List<Content>();
            }

            return _parsingService.GetContents(bestContentInfoForContents, localContent.Game, localContent.SceneSource);
        }
    }
}
