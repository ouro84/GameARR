using System;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileTableCleanupService
    {
        void Clean(Game game);
    }

    public class MediaFileTableCleanupService : IMediaFileTableCleanupService
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IContentService _contentService;
        private readonly IDiskProvider _diskProvider;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public MediaFileTableCleanupService(IMediaFileService mediaFileService,
                                            IContentService contentService,
                                            IDiskProvider diskProvider,
                                            IPlatformPathService platformPathService,
                                            Logger logger)
        {
            _mediaFileService = mediaFileService;
            _contentService = contentService;
            _diskProvider = diskProvider;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public void Clean(Game game)
        {
            var gameFiles = _mediaFileService.GetFilesByGame(game.Id);
            var contents = _contentService.GetContentByGame(game.Id);

            foreach (var gameFile in gameFiles)
            {
                var contentFile = gameFile;

                try
                {
                    var contentFilePath = _platformPathService.GetPath(game, contentFile);

                    if (!_diskProvider.ElementExists(contentFilePath))
                    {
                        _logger.Debug("File [{0}] no longer exists on disk, removing from db", contentFilePath);
                        _mediaFileService.Delete(gameFile, DeleteMediaFileReason.MissingFromDisk);
                        continue;
                    }

                    if (contents.None(e => e.ContentFileId == contentFile.Id))
                    {
                        _logger.Debug("File [{0}] is not assigned to any contents, removing from db", contentFilePath);
                        _mediaFileService.Delete(contentFile, DeleteMediaFileReason.NoLinkedContents);
                        continue;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to cleanup content file in DB: {0}", contentFile.Id);
                }
            }

            foreach (var e in contents)
            {
                var content = e;

                if (content.ContentFileId > 0 && gameFiles.None(f => f.Id == content.ContentFileId))
                {
                    content.ContentFileId = 0;
                    _contentService.UpdateContent(content);
                }
            }
        }
    }
}
