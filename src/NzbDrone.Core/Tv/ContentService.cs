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
        Content FindContent(int gameId, int absoluteEpisodeNumber);
        Content FindContentByTitle(int gameId, int platformId, string releaseTitle);
        Content FindContent(int gameId, string date, int? part);
        List<Content> GetContentByGame(int gameId);
        List<Content> GetContentsByGames(List<int> gameIds);
        List<Content> GetContentsByPort(int gameId, int platformId);
        List<Content> ContentsWithFiles(int gameId);
        PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, bool includeSpecials, HashSet<int> gameTags = null);
        List<Content> GetContentsByFileId(int episodeFileId);
        void UpdateContent(Content content);
        void SetContentMonitored(int contentId, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        void UpdateContents(List<Content> contents);
        void UpdateLastSearchTime(List<Content> contents);
        List<Content> ContentsBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials);
        void InsertMany(List<Content> contents);
        void UpdateMany(List<Content> contents);
        void DeleteMany(List<Content> contents);
        void SetContentMonitoredByPort(int gameId, int platformId, bool monitored);
        List<int> SetContentMonitoredByGame(int gameId, MonitorTypes monitor, int firstSeason, int lastSeason);
    }

    public class ContentService : IContentService,
                                  IHandle<EpisodeFileDeletedEvent>,
                                  IHandle<EpisodeFileAddedEvent>,
                                  IHandleAsync<GameDeletedEvent>,
                                  IHandleAsync<SeriesScannedEvent>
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

        public Content FindContent(int gameId, int absoluteEpisodeNumber)
        {
            return _contentRepository.Find(gameId, absoluteEpisodeNumber);
        }

        public Content FindContent(int gameId, string date, int? part)
        {
            return FindOneByAirDate(gameId, date, part);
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

        public Content FindContentByTitle(int gameId, int platformId, string releaseTitle)
        {
            // TODO: can replace this search mechanism with something smarter/faster/better
            var normalizedReleaseTitle = Parser.Parser.NormalizeEpisodeTitle(releaseTitle);
            var cleanNormalizedReleaseTitle = Parser.Parser.CleanSeriesTitle(normalizedReleaseTitle);
            var contents = _contentRepository.GetContents(gameId, platformId);

            var possibleMatches = contents.SelectMany(
                content => new[]
                {
                    new
                    {
                        Position = normalizedReleaseTitle.IndexOf(Parser.Parser.NormalizeEpisodeTitle(content.Title), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeEpisodeTitle(content.Title).Length,
                        Content = content
                    },
                    new
                    {
                        Position = cleanNormalizedReleaseTitle.IndexOf(Parser.Parser.CleanSeriesTitle(Parser.Parser.NormalizeEpisodeTitle(content.Title)), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeEpisodeTitle(content.Title).Length,
                        Content = content
                    }
                });

            var matches = possibleMatches
                                .Where(e => e.Content.Title.Length > 0 && e.Position >= 0)
                                .OrderBy(e => e.Position)
                                .ThenByDescending(e => e.Length)
                                .ToList();

            if (matches.Any())
            {
                return matches.First().Content;
            }

            return null;
        }

        public List<Content> ContentsWithFiles(int gameId)
        {
            return _contentRepository.ContentsWithFiles(gameId);
        }

        public PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, bool includeSpecials, HashSet<int> gameTags = null)
        {
            return _contentRepository.ContentsWithoutFiles(pagingSpec, includeSpecials, gameTags);
        }

        public List<Content> GetContentsByFileId(int episodeFileId)
        {
            return _contentRepository.GetContentByFileId(episodeFileId);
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

        public List<int> SetContentMonitoredByGame(int gameId, MonitorTypes monitor, int firstSeason, int lastSeason)
        {
            return _contentRepository.SetMonitored(gameId, monitor, firstSeason, lastSeason);
        }

        public void UpdateContents(List<Content> contents)
        {
            _contentRepository.UpdateMany(contents);
        }

        public void UpdateLastSearchTime(List<Content> contents)
        {
            _contentRepository.SetFields(contents, e => e.LastSearchTime);
        }

        public List<Content> ContentsBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials)
        {
            var contents = _contentRepository.ContentsBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored, includeSpecials);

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

        private Content FindOneByAirDate(int gameId, string date, int? part)
        {
            var contents = _contentRepository.Find(gameId, date);

            if (!contents.Any())
            {
                return null;
            }

            if (contents.Count == 1)
            {
                return contents.First();
            }

            _logger.Debug("Multiple episodes with the same air date were found, will exclude specials");

            var regularContents = contents.Where(e => e.PlatformId > 0).ToList();

            if (regularContents.Count == 1 && !part.HasValue)
            {
                _logger.Debug("Left with one episode after excluding specials");
                return regularContents.First();
            }
            else if (part.HasValue && part.Value <= regularContents.Count)
            {
                var sortedContents = regularContents.OrderBy(e => e.PlatformId)
                                                               .ThenBy(e => e.ContentNumber)
                                                                .ToList();

                return sortedContents[part.Value - 1];
            }

            throw new InvalidOperationException($"Multiple episodes with the same air date found. Date: {date}");
        }

        public void Handle(EpisodeFileDeletedEvent message)
        {
            foreach (var content in GetContentsByFileId(message.EpisodeFile.Id))
            {
                _logger.Debug("Detaching content {0} from file.", content.Id);

                var unmonitorContents = _configService.AutoUnmonitorPreviouslyDownloadedEpisodes;

                var unmonitorForReason = message.Reason != DeleteMediaFileReason.Upgrade &&
                                         message.Reason != DeleteMediaFileReason.ManualOverride &&
                                         message.Reason != DeleteMediaFileReason.MissingFromDisk;

                // If content is being unlinked because it's missing from disk store it for
                if (message.Reason == DeleteMediaFileReason.MissingFromDisk && unmonitorContents)
                {
                    lock (_cache)
                    {
                        var ids = _cache.Get(content.GameId.ToString(), () => new HashSet<int>());

                        ids.Add(content.Id);
                    }
                }

                _contentRepository.ClearFileId(content, unmonitorForReason && unmonitorContents);
            }
        }

        public void Handle(EpisodeFileAddedEvent message)
        {
            foreach (var content in message.EpisodeFile.Episodes.Value)
            {
                _contentRepository.SetFileId(content, message.EpisodeFile.Id);

                lock (_cache)
                {
                    var ids = _cache.Find(content.GameId.ToString());

                    if (ids?.Contains(content.Id) == true)
                    {
                        ids.Remove(content.Id);
                    }
                }

                _logger.Debug("Linking [{0}] > [{1}]", message.EpisodeFile.RelativePath, content);
            }
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            var contents = _contentRepository.GetContentsByGameIds(message.Games.Select(s => s.Id).ToList());
            _contentRepository.DeleteMany(contents);
        }

        public void HandleAsync(SeriesScannedEvent message)
        {
            lock (_cache)
            {
                var ids = _cache.Find(message.Series.Id.ToString());

                if (ids?.Any() == true)
                {
                    _contentRepository.SetMonitored(ids, false);
                }

                _cache.Remove(message.Series.Id.ToString());
            }
        }
    }
}
