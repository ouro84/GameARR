using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class ContentTitleSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IContentService _contentService;
        private readonly Logger _logger;

        public ContentTitleSpecification(IConfigService configService,
                                         IBuildFileNames buildFileNames,
                                         IContentService contentService,
                                         Logger logger)
        {
            _configService = configService;
            _buildFileNames = buildFileNames;
            _contentService = contentService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (localContent.ExistingFile)
            {
                _logger.Debug("{0} is in game folder, skipping check", localContent.Path);
                return ImportSpecDecision.Accept();
            }

            var contentTitleRequired = _configService.ContentTitleRequired;

            if (contentTitleRequired == ContentTitleRequiredType.Never)
            {
                _logger.Debug("Content titles are never required, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (!_buildFileNames.RequiresEpisodeTitle(localContent.Game, localContent.Contents))
            {
                _logger.Debug("File name format does not require content title, skipping check");
                return ImportSpecDecision.Accept();
            }

            var contents = localContent.Contents;
            var firstContent = contents.First();
            var contentsInPort = _contentService.GetContentsByPort(firstContent.GameId, firstContent.PlatformId);
            var allContentsOnTheSameDay = firstContent.ReleaseDate.HasValue && contents.All(e =>
                                              !e.ReleaseDate.HasValue ||
                                              e.ReleaseDate.Value == firstContent.ReleaseDate.Value);

            if (contentTitleRequired == ContentTitleRequiredType.BulkPortReleases &&
                allContentsOnTheSameDay &&
                contentsInPort.Count(e => !e.ReleaseDate.HasValue ||
                                            e.ReleaseDate.Value == firstContent.ReleaseDate.Value) < 4)
            {
                _logger.Debug("Content title only required for bulk port releases");
                return ImportSpecDecision.Accept();
            }

            foreach (var content in contents)
            {
                var releaseDate = content.ReleaseDate;
                var title = content.Title;

                if (releaseDate.HasValue && releaseDate.Value.Before(DateTime.UtcNow.AddHours(-48)))
                {
                    _logger.Debug("Content released more than 48 hours ago");
                    continue;
                }

                if (title.IsNullOrWhiteSpace())
                {
                    _logger.Debug("Content does not have a title and recently released");

                    return ImportSpecDecision.Reject(ImportRejectionReason.TitleMissing, "Content does not have a title and recently released");
                }

                if (title.Equals("TBA"))
                {
                    _logger.Debug("Content has a TBA title and recently released");

                    return ImportSpecDecision.Reject(ImportRejectionReason.TitleTba, "Content has a TBA title and recently released");
                }
            }

            return ImportSpecDecision.Accept();
        }
    }
}
