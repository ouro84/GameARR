using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IContentService
    {
        Content GetContent(int id);
        List<Content> GetContents(IEnumerable<int> ids);
        Content FindContent(int gameId, int platformId, int contentNumber);
        List<Content> GetContentByGame(int gameId);
        List<Content> GetContentsByGames(List<int> gameIds);
        List<Content> GetContentsByPort(int gameId, int platformId);
        List<Content> ContentsWithFiles(int gameId);
        PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, HashSet<int> gameTags = null);
        List<Content> GetContentsByFileId(int contentFileId);
        void UpdateContent(Content content);
        void SetContentMonitored(int contentId, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        void UpdateLastSearchTime(List<Content> contents);
        List<Content> ContentsBetweenDates(DateTime start, DateTime end, bool includeUnmonitored);
        void InsertMany(List<Content> contents);
        void UpdateMany(List<Content> contents);
        void DeleteMany(List<Content> contents);
        void SetContentMonitoredByPort(int gameId, int platformId, bool monitored);
        List<int> SetContentMonitoredByGame(int gameId, MonitorTypes monitor);
        List<int> GetMonitoredPlatformIds();
    }

    public class ContentService : IContentService,
                                  IHandle<ContentFileDeletedEvent>,
                                  IHandle<ContentFileAddedEvent>,
                                  IHandleAsync<GameDeletedEvent>,
                                  IHandleAsync<GameScannedEvent>
    {
        private readonly IContentRepository _contentRepository;
        private readonly IConfigService _configService;
        private readonly ICached<HashSet<int>> _cache;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ContentService(IContentRepository contentRepository, IConfigService configService, ICacheManager cacheManager, IEventAggregator eventAggregator, Logger logger)
        {
            _contentRepository = contentRepository;
            _configService = configService;
            _eventAggregator = eventAggregator;
            _cache = cacheManager.GetCache<HashSet<int>>(GetType());
            _logger = logger;
        }

        public Content GetContent(int id)
        {
            return _contentRepository.Get(id);
        }

        public List<Content> GetContents(IEnumerable<int> ids)
        {
            return _contentRepository.Get(ids).ToList();
        }

        public Content FindContent(int gameId, int platformId, int contentNumber)
        {
            return _contentRepository.Find(gameId, platformId, contentNumber);
        }

        public List<Content> GetContentByGame(int gameId)
        {
            return _contentRepository.GetContents(gameId).ToList();
        }

        public List<Content> GetContentsByGames(List<int> gameIds)
        {
            return _contentRepository.GetContentsByGameIds(gameIds).ToList();
        }

        public List<Content> GetContentsByPort(int gameId, int platformId)
        {
            return _contentRepository.GetContents(gameId, platformId);
        }

        public List<Content> ContentsWithFiles(int gameId)
        {
            return _contentRepository.ContentsWithFiles(gameId);
        }

        public PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, HashSet<int> gameTags = null)
        {
            return _contentRepository.ContentsWithoutFiles(pagingSpec, gameTags);
        }

        public List<Content> GetContentsByFileId(int contentFileId)
        {
            return _contentRepository.GetContentByFileId(contentFileId);
        }

        public void UpdateContent(Content content)
        {
            _contentRepository.Update(content);
        }

        public void SetContentMonitored(int contentId, bool monitored)
        {
            var content = _contentRepository.Get(contentId);
            _contentRepository.SetMonitoredFlat(content, monitored);

            _logger.Debug("Monitored flag for Content:{0} was set to {1}", contentId, monitored);

            _eventAggregator.PublishEvent(new GameContentsMonitoredChangedEvent([content.GameId]));
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var contentIds = ids.ToList();

            _contentRepository.SetMonitored(contentIds, monitored);

            var gameIds = _contentRepository.Get(contentIds).Select(e => e.GameId).Distinct().ToList();

            _eventAggregator.PublishEvent(new GameContentsMonitoredChangedEvent(gameIds));
        }

        public void SetContentMonitoredByPort(int gameId, int platformId, bool monitored)
        {
            _contentRepository.SetMonitoredByPort(gameId, platformId, monitored);
        }

        public List<int> SetContentMonitoredByGame(int gameId, MonitorTypes monitor)
        {
            return _contentRepository.SetMonitored(gameId, monitor);
        }

        public List<int> GetMonitoredPlatformIds()
        {
            return _contentRepository.GetMonitoredPlatformIds();
        }

        public void UpdateLastSearchTime(List<Content> contents)
        {
            _contentRepository.SetFields(contents, e => e.LastSearchTime);
        }

        public List<Content> ContentsBetweenDates(DateTime start, DateTime end, bool includeUnmonitored)
        {
            var contents = _contentRepository.ContentsBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored);

            return contents;
        }

        public void InsertMany(List<Content> contents)
        {
            _contentRepository.InsertMany(contents);
        }

        public void UpdateMany(List<Content> contents)
        {
            _contentRepository.UpdateMany(contents);
        }

        public void DeleteMany(List<Content> contents)
        {
            _contentRepository.DeleteMany(contents);
        }

        public void Handle(ContentFileDeletedEvent message)
        {
            var unmonitoredGameIds = new HashSet<int>();

            foreach (var content in GetContentsByFileId(message.ContentFile.Id))
            {
                _logger.Debug("Detaching content {0} from file.", content.Id);

                var unmonitorContents = _configService.AutoUnmonitorPreviouslyDownloadedContents;

                var unmonitorForReason = message.Reason != DeleteMediaFileReason.Upgrade &&
                                         message.Reason != DeleteMediaFileReason.ManualOverride &&
                                         message.Reason != DeleteMediaFileReason.MissingFromDisk;

                // Whatever the setting, or a release would be grabbed for the Content that the user has just unlinked
                var unmonitor = unmonitorForReason && (unmonitorContents || message.Reason == DeleteMediaFileReason.Unlinked);

                // If content is being unlinked because it's missing from disk store it for
                if (message.Reason == DeleteMediaFileReason.MissingFromDisk && unmonitorContents)
                {
                    lock (_cache)
                    {
                        var ids = _cache.Get(content.GameId.ToString(), () => new HashSet<int>());

                        ids.Add(content.Id);
                    }
                }

                if (content.Monitored && unmonitor)
                {
                    unmonitoredGameIds.Add(content.GameId);
                }

                _contentRepository.ClearFileId(content, unmonitor);
            }

            if (unmonitoredGameIds.Any())
            {
                _eventAggregator.PublishEvent(new GameContentsMonitoredChangedEvent(unmonitoredGameIds.ToList()));
            }
        }

        public void Handle(ContentFileAddedEvent message)
        {
            foreach (var content in message.ContentFile.Contents.Value)
            {
                _contentRepository.SetFileId(content, message.ContentFile.Id);

                lock (_cache)
                {
                    var ids = _cache.Find(content.GameId.ToString());

                    if (ids?.Contains(content.Id) == true)
                    {
                        ids.Remove(content.Id);
                    }
                }

                _logger.Debug("Linking [{0}] > [{1}]", message.ContentFile.RelativePath, content);
            }
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            var contents = _contentRepository.GetContentsByGameIds(message.Games.Select(s => s.Id).ToList());
            _contentRepository.DeleteMany(contents);
        }

        public void HandleAsync(GameScannedEvent message)
        {
            bool hasMissingContents;

            lock (_cache)
            {
                var ids = _cache.Find(message.Game.Id.ToString());

                hasMissingContents = ids?.Any() == true;

                if (hasMissingContents)
                {
                    _contentRepository.SetMonitored(ids, false);
                }

                _cache.Remove(message.Game.Id.ToString());
            }

            if (hasMissingContents)
            {
                _eventAggregator.PublishEvent(new GameContentsMonitoredChangedEvent([message.Game.Id]));
            }
        }
    }
}
