using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileService
    {
        ContentFile Add(ContentFile contentFile);
        void Update(ContentFile contentFile);
        void Update(List<ContentFile> contentFiles);
        void Delete(ContentFile contentFile, DeleteMediaFileReason reason);
        List<ContentFile> GetFilesByGame(int gameId);
        List<ContentFile> GetFilesByGameIds(List<int> gameIds);
        List<ContentFile> GetFilesByPort(int gameId, int platformId);
        List<ContentFile> GetFiles(IEnumerable<int> ids);
        ContentFile Get(int id);
        List<ContentFile> Get(IEnumerable<int> ids);
        List<ContentFile> GetFilesByPlatform(int platformId);
    }

    public class MediaFileService : IMediaFileService, IHandleAsync<GameDeletedEvent>
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public MediaFileService(IMediaFileRepository mediaFileRepository, IEventAggregator eventAggregator, IPlatformPathService platformPathService, Logger logger)
        {
            _mediaFileRepository = mediaFileRepository;
            _eventAggregator = eventAggregator;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public ContentFile Add(ContentFile contentFile)
        {
            var addedFile = _mediaFileRepository.Insert(contentFile);
            _eventAggregator.PublishEvent(new ContentFileAddedEvent(addedFile));
            return addedFile;
        }

        public void Update(ContentFile contentFile)
        {
            _mediaFileRepository.Update(contentFile);
        }

        public void Update(List<ContentFile> contentFiles)
        {
            _mediaFileRepository.UpdateMany(contentFiles);
        }

        public void Delete(ContentFile contentFile, DeleteMediaFileReason reason)
        {
            // Little hack so we have the contents and game attached for the event consumers
            contentFile.Contents.LazyLoad();
            contentFile.Game.LazyLoad();

            // The folder of the Platform may have been removed from the settings since
            if (_platformPathService.TryGetPath(contentFile, out var path))
            {
                contentFile.Path = path;
            }

            _mediaFileRepository.Delete(contentFile);
            _eventAggregator.PublishEvent(new ContentFileDeletedEvent(contentFile, reason));
        }

        public List<ContentFile> GetFilesByGame(int gameId)
        {
            return _mediaFileRepository.GetFilesByGame(gameId);
        }

        public List<ContentFile> GetFilesByGameIds(List<int> gameIds)
        {
            return _mediaFileRepository.GetFilesByGameIds(gameIds);
        }

        public List<ContentFile> GetFilesByPort(int gameId, int platformId)
        {
            return _mediaFileRepository.GetFilesByPort(gameId, platformId);
        }

        public List<ContentFile> GetFiles(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public ContentFile Get(int id)
        {
            return _mediaFileRepository.Get(id);
        }

        public List<ContentFile> Get(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<ContentFile> GetFilesByPlatform(int platformId)
        {
            return _mediaFileRepository.GetFilesByPlatform(platformId);
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            _mediaFileRepository.DeleteForGames(message.Games.Select(s => s.Id).ToList());
        }
    }
}
