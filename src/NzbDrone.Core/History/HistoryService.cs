using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.History
{
    public interface IHistoryService
    {
        PagingSpec<ContentHistory> Paged(PagingSpec<ContentHistory> pagingSpec, int[] languages, int[] qualities);
        ContentHistory MostRecentForContent(int contentId);
        List<ContentHistory> FindByContentId(int contentId);
        ContentHistory MostRecentForDownloadId(string downloadId);
        ContentHistory Get(int historyId);
        List<ContentHistory> GetByGame(int gameId, ContentHistoryEventType? eventType);
        List<ContentHistory> GetByPort(int gameId, int platformId, ContentHistoryEventType? eventType);
        List<ContentHistory> GetByContent(int contentId, ContentHistoryEventType? eventType);
        List<ContentHistory> Find(string downloadId, ContentHistoryEventType eventType);
        List<ContentHistory> FindByDownloadId(string downloadId);
        string FindDownloadId(EpisodeImportedEvent trackedDownload);
        List<ContentHistory> Since(DateTime date, ContentHistoryEventType? eventType);
    }

    public class HistoryService : IHistoryService,
                                  IHandle<ContentGrabbedEvent>,
                                  IHandle<EpisodeImportedEvent>,
                                  IHandle<DownloadFailedEvent>,
                                  IHandle<EpisodeFileDeletedEvent>,
                                  IHandle<EpisodeFileRenamedEvent>,
                                  IHandle<GameDeletedEvent>,
                                  IHandle<DownloadIgnoredEvent>
    {
        private readonly IHistoryRepository _historyRepository;
        private readonly Logger _logger;

        public HistoryService(IHistoryRepository historyRepository, Logger logger)
        {
            _historyRepository = historyRepository;
            _logger = logger;
        }

        public PagingSpec<ContentHistory> Paged(PagingSpec<ContentHistory> pagingSpec, int[] languages, int[] qualities)
        {
            return _historyRepository.GetPaged(pagingSpec, languages, qualities);
        }

        public ContentHistory MostRecentForContent(int contentId)
        {
            return _historyRepository.MostRecentForContent(contentId);
        }

        public List<ContentHistory> FindByContentId(int contentId)
        {
            return _historyRepository.FindByContentId(contentId);
        }

        public ContentHistory MostRecentForDownloadId(string downloadId)
        {
            return _historyRepository.MostRecentForDownloadId(downloadId);
        }

        public ContentHistory Get(int historyId)
        {
            return _historyRepository.Get(historyId);
        }

        public List<ContentHistory> GetByGame(int gameId, ContentHistoryEventType? eventType)
        {
            return _historyRepository.GetByGame(gameId, eventType);
        }

        public List<ContentHistory> GetByPort(int gameId, int platformId, ContentHistoryEventType? eventType)
        {
            return _historyRepository.GetByPort(gameId, platformId, eventType);
        }

        public List<ContentHistory> GetByContent(int contentId, ContentHistoryEventType? eventType)
        {
            return _historyRepository.GetByContent(contentId, eventType);
        }

        public List<ContentHistory> Find(string downloadId, ContentHistoryEventType eventType)
        {
            return _historyRepository.FindByDownloadId(downloadId).Where(c => c.EventType == eventType).ToList();
        }

        public List<ContentHistory> FindByDownloadId(string downloadId)
        {
            return _historyRepository.FindByDownloadId(downloadId);
        }

        public string FindDownloadId(EpisodeImportedEvent trackedDownload)
        {
            _logger.Debug("Trying to find downloadId for {0} from history", trackedDownload.ImportedEpisode.Path);

            var contentIds = trackedDownload.ContentInfo.Contents.Select(c => c.Id).ToList();
            var allHistory = _historyRepository.FindDownloadHistory(trackedDownload.ContentInfo.Game.Id, trackedDownload.ImportedEpisode.Quality);

            // Find download related items for these contents
            var contentHistory = allHistory.Where(h => contentIds.Contains(h.ContentId)).ToList();

            var processedDownloadId = contentHistory
                .Where(c => c.EventType != ContentHistoryEventType.Grabbed && c.DownloadId != null)
                .Select(c => c.DownloadId);

            var stillDownloading = contentHistory.Where(c => c.EventType == ContentHistoryEventType.Grabbed && !processedDownloadId.Contains(c.DownloadId)).ToList();

            string downloadId = null;

            if (stillDownloading.Any())
            {
                foreach (var matchingHistory in trackedDownload.ContentInfo.Contents.Select(e => stillDownloading.Where(c => c.ContentId == e.Id).ToList()))
                {
                    if (matchingHistory.Count != 1)
                    {
                        return null;
                    }

                    var newDownloadId = matchingHistory.Single().DownloadId;

                    if (downloadId == null || downloadId == newDownloadId)
                    {
                        downloadId = newDownloadId;
                    }
                    else
                    {
                        return null;
                    }
                }
            }

            return downloadId;
        }

        public void Handle(ContentGrabbedEvent message)
        {
            foreach (var content in message.RemoteContent.Contents)
            {
                var history = new ContentHistory
                {
                    EventType = ContentHistoryEventType.Grabbed,
                    Date = DateTime.UtcNow,
                    Quality = message.RemoteContent.ParsedContentInfo.Quality,
                    SourceTitle = message.RemoteContent.Release.Title,
                    GameId = content.GameId,
                    ContentId = content.Id,
                    DownloadId = message.DownloadId,
                    Languages = message.RemoteContent.Languages,
                };

                history.Data.Add("Indexer", message.RemoteContent.Release.Indexer);
                history.Data.Add("NzbInfoUrl", message.RemoteContent.Release.InfoUrl);
                history.Data.Add("ReleaseGroup", message.RemoteContent.ParsedContentInfo.ReleaseGroup);
                history.Data.Add("Age", message.RemoteContent.Release.Age.ToString());
                history.Data.Add("AgeHours", message.RemoteContent.Release.AgeHours.ToString());
                history.Data.Add("AgeMinutes", message.RemoteContent.Release.AgeMinutes.ToString());
                history.Data.Add("PublishedDate", message.RemoteContent.Release.PublishDate.ToUniversalTime().ToString("s") + "Z");
                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.DownloadClientName);
                history.Data.Add("Size", message.RemoteContent.Release.Size.ToString());
                history.Data.Add("DownloadUrl", message.RemoteContent.Release.DownloadUrl);
                history.Data.Add("Guid", message.RemoteContent.Release.Guid);
                history.Data.Add("TvdbId", message.RemoteContent.Release.TvdbId.ToString());
                history.Data.Add("TvRageId", message.RemoteContent.Release.TvRageId.ToString());
                history.Data.Add("ImdbId", message.RemoteContent.Release.ImdbId);
                history.Data.Add("Protocol", ((int)message.RemoteContent.Release.DownloadProtocol).ToString());
                history.Data.Add("CustomFormatScore", message.RemoteContent.CustomFormatScore.ToString());
                history.Data.Add("GameMatchType", message.RemoteContent.GameMatchType.ToString());
                history.Data.Add("ReleaseSource", message.RemoteContent.ReleaseSource.ToString());
                history.Data.Add("IndexerFlags", message.RemoteContent.Release.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.RemoteContent.ParsedContentInfo.ReleaseType.ToString());

                if (!message.RemoteContent.ParsedContentInfo.ReleaseHash.IsNullOrWhiteSpace())
                {
                    history.Data.Add("ReleaseHash", message.RemoteContent.ParsedContentInfo.ReleaseHash);
                }

                if (message.RemoteContent.Release is TorrentInfo torrentRelease)
                {
                    history.Data.Add("TorrentInfoHash", torrentRelease.InfoHash);
                }

                _historyRepository.Insert(history);
            }
        }

        public void Handle(EpisodeImportedEvent message)
        {
            if (!message.NewDownload)
            {
                return;
            }

            var downloadId = message.DownloadId;

            if (downloadId.IsNullOrWhiteSpace())
            {
                downloadId = FindDownloadId(message);
            }

            foreach (var content in message.ContentInfo.Contents)
            {
                var history = new ContentHistory
                {
                    EventType = ContentHistoryEventType.DownloadFolderImported,
                    Date = DateTime.UtcNow,
                    Quality = message.ContentInfo.Quality,
                    SourceTitle = message.ImportedEpisode.SceneName ?? Path.GetFileNameWithoutExtension(message.ContentInfo.Path),
                    GameId = message.ImportedEpisode.SeriesId,
                    ContentId = content.Id,
                    DownloadId = downloadId,
                    Languages = message.ContentInfo.Languages
                };

                history.Data.Add("FileId", message.ImportedEpisode.Id.ToString());
                history.Data.Add("DroppedPath", message.ContentInfo.Path);
                history.Data.Add("ImportedPath", Path.Combine(message.ContentInfo.Game.Path, message.ImportedEpisode.RelativePath));
                history.Data.Add("DownloadClient", message.DownloadClientInfo?.Type);
                history.Data.Add("DownloadClientName", message.DownloadClientInfo?.Name);
                history.Data.Add("ReleaseGroup", message.ContentInfo.ReleaseGroup);
                history.Data.Add("CustomFormatScore", message.ContentInfo.CustomFormatScore.ToString());
                history.Data.Add("Size", message.ContentInfo.Size.ToString());
                history.Data.Add("IndexerFlags", message.ImportedEpisode.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.ImportedEpisode.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(DownloadFailedEvent message)
        {
            foreach (var contentId in message.ContentIds)
            {
                var history = new ContentHistory
                {
                    EventType = ContentHistoryEventType.DownloadFailed,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    GameId = message.GameId,
                    ContentId = contentId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.TrackedDownload?.DownloadItem.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("Source", message.Source);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteContent?.ParsedContentInfo?.ReleaseGroup ?? message.Data.GetValueOrDefault(ContentHistory.RELEASE_GROUP));
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString() ?? message.Data.GetValueOrDefault(ContentHistory.SIZE));
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteContent?.Release?.Indexer ?? message.Data.GetValueOrDefault(ContentHistory.INDEXER));

                _historyRepository.Insert(history);
            }
        }

        public void Handle(EpisodeFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.NoLinkedEpisodes)
            {
                _logger.Debug("Removing content file from DB as part of cleanup routine, not creating history event.");
                return;
            }
            else if (message.Reason == DeleteMediaFileReason.ManualOverride)
            {
                _logger.Debug("Removing content file from DB as part of manual override of existing file, not creating history event.");
                return;
            }

            foreach (var content in message.EpisodeFile.Episodes.Value)
            {
                var history = new ContentHistory
                {
                    EventType = ContentHistoryEventType.ContentFileDeleted,
                    Date = DateTime.UtcNow,
                    Quality = message.EpisodeFile.Quality,
                    SourceTitle = message.EpisodeFile.Path,
                    GameId = message.EpisodeFile.SeriesId,
                    ContentId = content.Id,
                    Languages = message.EpisodeFile.Languages
                };

                history.Data.Add("Reason", message.Reason.ToString());
                history.Data.Add("ReleaseGroup", message.EpisodeFile.ReleaseGroup);
                history.Data.Add("Size", message.EpisodeFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.EpisodeFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.EpisodeFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(EpisodeFileRenamedEvent message)
        {
            var sourcePath = message.OriginalPath;
            var sourceRelativePath = message.Series.Path.GetRelativePath(message.OriginalPath);
            var path = Path.Combine(message.Series.Path, message.EpisodeFile.RelativePath);
            var relativePath = message.EpisodeFile.RelativePath;

            foreach (var content in message.EpisodeFile.Episodes.Value)
            {
                var history = new ContentHistory
                {
                    EventType = ContentHistoryEventType.ContentFileRenamed,
                    Date = DateTime.UtcNow,
                    Quality = message.EpisodeFile.Quality,
                    SourceTitle = message.OriginalPath,
                    GameId = message.EpisodeFile.SeriesId,
                    ContentId = content.Id,
                    Languages = message.EpisodeFile.Languages
                };

                history.Data.Add("SourcePath", sourcePath);
                history.Data.Add("SourceRelativePath", sourceRelativePath);
                history.Data.Add("Path", path);
                history.Data.Add("RelativePath", relativePath);
                history.Data.Add("ReleaseGroup", message.EpisodeFile.ReleaseGroup);
                history.Data.Add("Size", message.EpisodeFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.EpisodeFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.EpisodeFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(DownloadIgnoredEvent message)
        {
            var historyToAdd = new List<ContentHistory>();

            foreach (var contentId in message.ContentIds)
            {
                var history = new ContentHistory
                {
                    EventType = ContentHistoryEventType.DownloadIgnored,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    GameId = message.GameId,
                    ContentId = contentId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClientInfo.Type);
                history.Data.Add("DownloadClientName", message.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteContent?.ParsedContentInfo?.ReleaseGroup);
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString());
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteContent?.Release?.Indexer);
                history.Data.Add("ReleaseType", message.TrackedDownload?.RemoteContent?.ParsedContentInfo?.ReleaseType.ToString());

                historyToAdd.Add(history);
            }

            _historyRepository.InsertMany(historyToAdd);
        }

        public void Handle(GameDeletedEvent message)
        {
            _historyRepository.DeleteForGames(message.Games.Select(m => m.Id).ToList());
        }

        public List<ContentHistory> Since(DateTime date, ContentHistoryEventType? eventType)
        {
            return _historyRepository.Since(date, eventType);
        }
    }
}
