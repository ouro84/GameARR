using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.History;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Download.TrackedDownloads
{
    public interface ITrackedDownloadService
    {
        TrackedDownload Find(string downloadId);
        void StopTracking(string downloadId);
        void StopTracking(List<string> downloadIds);
        TrackedDownload TrackDownload(DownloadClientDefinition downloadClient, DownloadClientItem downloadItem);
        List<TrackedDownload> GetTrackedDownloads();
        void UpdateTrackable(List<TrackedDownload> trackedDownloads);
        void StopTrackingMissing(int downloadClientId, List<string> downloadIds);
    }

    public class TrackedDownloadService : ITrackedDownloadService,
                                          IHandle<ContentGrabbedEvent>,
                                          IHandle<ContentInfoRefreshedEvent>,
                                          IHandle<GameAddedEvent>,
                                          IHandle<GameEditedEvent>,
                                          IHandle<GameBulkEditedEvent>,
                                          IHandle<GameDeletedEvent>
    {
        private readonly IParsingService _parsingService;
        private readonly IHistoryService _historyService;
        private readonly IGameService _gameService;
        private readonly IDownloadHistoryService _downloadHistoryService;
        private readonly IRemoteContentAggregationService _aggregationService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        private readonly ICached<TrackedDownload> _cache;

        public TrackedDownloadService(IParsingService parsingService,
                                      IHistoryService historyService,
                                      IGameService gameService,
                                      IDownloadHistoryService downloadHistoryService,
                                      IRemoteContentAggregationService aggregationService,
                                      ICustomFormatCalculationService formatCalculator,
                                      IEventAggregator eventAggregator,
                                      ICacheManager cacheManager,
                                      Logger logger)
        {
            _parsingService = parsingService;
            _historyService = historyService;
            _gameService = gameService;
            _downloadHistoryService = downloadHistoryService;
            _aggregationService = aggregationService;
            _formatCalculator = formatCalculator;
            _eventAggregator = eventAggregator;
            _logger = logger;

            _cache = cacheManager.GetCache<TrackedDownload>(GetType());
        }

        public TrackedDownload Find(string downloadId)
        {
            return _cache.Find(downloadId);
        }

        public void StopTracking(string downloadId)
        {
            var trackedDownload = _cache.Find(downloadId);

            _cache.Remove(downloadId);
            _eventAggregator.PublishEvent(new TrackedDownloadsRemovedEvent(new List<TrackedDownload> { trackedDownload }));
        }

        public void StopTracking(List<string> downloadIds)
        {
            var trackedDownloads = new List<TrackedDownload>();

            foreach (var downloadId in downloadIds)
            {
                var trackedDownload = _cache.Find(downloadId);
                _cache.Remove(downloadId);
                trackedDownloads.Add(trackedDownload);
            }

            _eventAggregator.PublishEvent(new TrackedDownloadsRemovedEvent(trackedDownloads));
        }

        public TrackedDownload TrackDownload(DownloadClientDefinition downloadClient, DownloadClientItem downloadItem)
        {
            var existingItem = Find(downloadItem.DownloadId);

            if (existingItem != null && existingItem.State != TrackedDownloadState.Downloading)
            {
                LogItemChange(existingItem, existingItem.DownloadItem, downloadItem);

                existingItem.DownloadItem = downloadItem;
                existingItem.IsTrackable = true;

                return existingItem;
            }

            var trackedDownload = new TrackedDownload
            {
                DownloadClient = downloadClient.Id,
                DownloadItem = downloadItem,
                Protocol = downloadClient.Protocol,
                IsTrackable = true,
                HasNotifiedManualInteractionRequired = existingItem?.HasNotifiedManualInteractionRequired ?? false
            };

            try
            {
                var downloadHistory = _downloadHistoryService.GetLatestDownloadHistoryItem(downloadItem.DownloadId);

                if (downloadHistory != null)
                {
                    var state = GetStateFromHistory(downloadHistory.EventType);
                    trackedDownload.State = state;
                }

                var parsedContentInfo = GameReleaseParser.Parse(trackedDownload.DownloadItem.Title);

                if (parsedContentInfo != null)
                {
                    trackedDownload.RemoteContent = downloadHistory is { EventType: DownloadHistoryEventType.DownloadImported }
                        ? _parsingService.Map(parsedContentInfo, _gameService.GetGame(downloadHistory.GameId))
                        : _parsingService.Map(parsedContentInfo);
                }

                var historyItems = _historyService.FindByDownloadId(downloadItem.DownloadId)
                    .OrderByDescending(h => h.Date)
                    .ToList();

                if (historyItems.Any())
                {
                    var firstHistoryItem = historyItems.First();
                    var grabbedEvent = historyItems.FirstOrDefault(v => v.EventType == ContentHistoryEventType.Grabbed);

                    trackedDownload.Indexer = grabbedEvent?.Data?.GetValueOrDefault("indexer");
                    trackedDownload.Added = grabbedEvent?.Date;

                    if (parsedContentInfo == null ||
                        trackedDownload.RemoteContent?.Game == null ||
                        trackedDownload.RemoteContent.Contents.Empty())
                    {
                        // Try parsing the original source title
                        parsedContentInfo = GameReleaseParser.Parse(firstHistoryItem.SourceTitle);

                        if (parsedContentInfo != null)
                        {
                            trackedDownload.RemoteContent = _parsingService.Map(parsedContentInfo,
                                firstHistoryItem.GameId,
                                historyItems.Where(v => v.EventType == ContentHistoryEventType.Grabbed)
                                    .Select(h => h.ContentId).Distinct());
                        }
                    }

                    if (trackedDownload.RemoteContent != null)
                    {
                        // The download client may rename the release, the grab keeps what decided it
                        if (grabbedEvent?.Criteria != null && trackedDownload.RemoteContent.ParsedContentInfo != null)
                        {
                            trackedDownload.RemoteContent.ParsedContentInfo.Criteria = grabbedEvent.Criteria;
                        }

                        trackedDownload.RemoteContent.Release ??= new ReleaseInfo();
                        trackedDownload.RemoteContent.Release.Indexer = trackedDownload.Indexer;
                        trackedDownload.RemoteContent.Release.Title = trackedDownload.RemoteContent.ParsedContentInfo?.ReleaseTitle;

                        if (Enum.TryParse(grabbedEvent?.Data?.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            trackedDownload.RemoteContent.Release.IndexerFlags = flags;
                        }

                        if (downloadHistory != null)
                        {
                            trackedDownload.RemoteContent.Release.IndexerId = downloadHistory.IndexerId;
                        }
                    }
                }

                if (trackedDownload.RemoteContent != null)
                {
                    _aggregationService.Augment(trackedDownload.RemoteContent);

                    // Calculate custom formats
                    trackedDownload.RemoteContent.CustomFormats = _formatCalculator.ParseCustomFormat(trackedDownload.RemoteContent, downloadItem.TotalSize);
                }

                WarnIfAmbiguous(trackedDownload);

                // Track it so it can be displayed in the queue even though we can't determine which game it is for
                if (trackedDownload.RemoteContent == null)
                {
                    _logger.Trace("No Content found for download '{0}'", trackedDownload.DownloadItem.Title);
                }
            }
            catch (Exception e)
            {
                _logger.Debug(e, "Failed to find content for " + downloadItem.Title);

                trackedDownload.Warn("Unable to parse contents from title");
            }

            LogItemChange(trackedDownload, existingItem?.DownloadItem, trackedDownload.DownloadItem);

            _cache.Set(trackedDownload.DownloadItem.DownloadId, trackedDownload);
            return trackedDownload;
        }

        public List<TrackedDownload> GetTrackedDownloads()
        {
            return _cache.Values.ToList();
        }

        public void UpdateTrackable(List<TrackedDownload> trackedDownloads)
        {
            var untrackable = GetTrackedDownloads().ExceptBy(t => t.DownloadItem.DownloadId, trackedDownloads, t => t.DownloadItem.DownloadId, StringComparer.CurrentCulture).ToList();

            foreach (var trackedDownload in untrackable)
            {
                trackedDownload.IsTrackable = false;
            }
        }

        public void StopTrackingMissing(int downloadClientId, List<string> downloadIds)
        {
            var present = downloadIds.ToHashSet();
            var missing = GetTrackedDownloads().Where(t => t.DownloadClient == downloadClientId && !present.Contains(t.DownloadItem.DownloadId));

            foreach (var trackedDownload in missing)
            {
                _cache.Remove(trackedDownload.DownloadItem.DownloadId);
            }
        }

        private void LogItemChange(TrackedDownload trackedDownload, DownloadClientItem existingItem, DownloadClientItem downloadItem)
        {
            if (existingItem == null ||
                existingItem.Status != downloadItem.Status ||
                existingItem.CanBeRemoved != downloadItem.CanBeRemoved ||
                existingItem.CanMoveFiles != downloadItem.CanMoveFiles)
            {
                _logger.Debug("Tracking '{0}:{1}': ClientState={2}{3} GameARRStage={4} Content='{5}' OutputPath={6}.",
                    downloadItem.DownloadClientInfo.Name,
                    downloadItem.Title,
                    downloadItem.Status,
                    downloadItem.CanBeRemoved ? "" : downloadItem.CanMoveFiles ? " (busy)" : " (readonly)",
                    trackedDownload.State,
                    trackedDownload.RemoteContent?.ParsedContentInfo,
                    downloadItem.OutputPath);
            }
        }

        private void UpdateCachedItem(TrackedDownload trackedDownload)
        {
            var parsedContentInfo = GameReleaseParser.Parse(trackedDownload.DownloadItem.Title);

            if (parsedContentInfo != null)
            {
                // The name of a PC release does not say its platform, the category of the indexer did when it was grabbed
                parsedContentInfo.PlatformKey ??= trackedDownload.RemoteContent?.Platform?.Key;
                parsedContentInfo.Criteria = trackedDownload.RemoteContent?.ParsedContentInfo?.Criteria ?? parsedContentInfo.Criteria;
            }

            trackedDownload.RemoteContent = parsedContentInfo == null ? null : _parsingService.Map(parsedContentInfo);

            _aggregationService.Augment(trackedDownload.RemoteContent);

            WarnIfAmbiguous(trackedDownload);
        }

        private static void WarnIfAmbiguous(TrackedDownload trackedDownload)
        {
            if (trackedDownload.RemoteContent is { Game: null } && trackedDownload.RemoteContent.AmbiguousGames.IsAmbiguous())
            {
                trackedDownload.Warn("Unable to import automatically. {0}", trackedDownload.RemoteContent.AmbiguousGames.ToAmbiguousGamesMessage());
            }
        }

        private static TrackedDownloadState GetStateFromHistory(DownloadHistoryEventType eventType)
        {
            switch (eventType)
            {
                case DownloadHistoryEventType.DownloadImported:
                    return TrackedDownloadState.Imported;
                case DownloadHistoryEventType.DownloadFailed:
                    return TrackedDownloadState.Failed;
                case DownloadHistoryEventType.DownloadIgnored:
                    return TrackedDownloadState.Ignored;
                default:
                    return TrackedDownloadState.Downloading;
            }
        }

        public void Handle(ContentGrabbedEvent message)
        {
            if (message.DownloadId.IsNullOrWhiteSpace())
            {
                return;
            }

            var trackedDownload = _cache.Find(message.DownloadId);

            if (trackedDownload is { State: TrackedDownloadState.Imported or
                                            TrackedDownloadState.Failed or
                                            TrackedDownloadState.Ignored })
            {
                _cache.Remove(message.DownloadId);
            }
        }

        public void Handle(ContentInfoRefreshedEvent message)
        {
            var removedContentIds = message.Removed.Select(e => e.Id).ToHashSet();

            var cachedItems = _cache.Values.Where(t =>
                                        t.RemoteContent?.Contents != null &&
                                        t.RemoteContent.Contents.Any(e => removedContentIds.Contains(e.Id)))
                                    .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(GameAddedEvent message)
        {
            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteContent?.Game == null ||
                    message.Game?.IgdbId == t.RemoteContent.Game.IgdbId ||
                    SharesTitle(t.RemoteContent, message.Game))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(GameEditedEvent message)
        {
            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteContent?.Game != null &&
                    t.RemoteContent.Game.Id == message.Game?.Id)
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(GameBulkEditedEvent message)
        {
            var gameIds = message.Games.Select(s => s.Id).ToHashSet();

            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteContent?.Game != null &&
                    gameIds.Contains(t.RemoteContent.Game.Id))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(GameDeletedEvent message)
        {
            var gameIds = message.Games.Select(s => s.Id).ToHashSet();

            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteContent != null &&
                    ((t.RemoteContent.Game != null && gameIds.Contains(t.RemoteContent.Game.Id)) ||
                     (t.RemoteContent.AmbiguousGames?.Any(a => gameIds.Contains(a.Id)) ?? false)))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        private static bool SharesTitle(RemoteContent remoteContent, Game game)
        {
            var cleanTitle = remoteContent.ParsedContentInfo?.GameTitle?.CleanGameTitle();

            if (cleanTitle.IsNullOrWhiteSpace() || game == null)
            {
                return false;
            }

            return cleanTitle == game.CleanTitle || game.AlternativeTitles.Any(t => t.CleanTitle == cleanTitle);
        }
    }
}
