using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using Sonarr.Api.V5.Contents;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Api.V5.Games;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Queue
{
    public class QueueResource : RestResource
    {
        public int? GameId { get; set; }
        public IEnumerable<int> ContentIds { get; set; } = [];
        public List<QueuePortResource> Ports { get; set; } = [];
        public GameResource? Game { get; set; }
        public List<ContentResource>? Contents { get; set; }
        public List<Language> Languages { get; set; } = [];
        public QualityModel Quality { get; set; } = new(NzbDrone.Core.Qualities.Quality.Unknown);
        public ReleaseCriteria? Criteria { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public decimal Size { get; set; }
        public string? Title { get; set; }
        public decimal SizeLeft { get; set; }
        public TimeSpan? TimeLeft { get; set; }
        public DateTime? EstimatedCompletionTime { get; set; }
        public DateTime? Added { get; set; }
        public QueueStatus Status { get; set; }
        public TrackedDownloadStatus? TrackedDownloadStatus { get; set; }
        public TrackedDownloadState? TrackedDownloadState { get; set; }
        public List<TrackedDownloadStatusMessage>? StatusMessages { get; set; }
        public string? ErrorMessage { get; set; }
        public string? DownloadId { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string? DownloadClient { get; set; }
        public bool DownloadClientHasPostImportCategory { get; set; }
        public string? Indexer { get; set; }
        public string? OutputPath { get; set; }
        public int ContentsWithFilesCount { get; set; }
    }

    public static class QueueResourceMapper
    {
        public static QueueResource ToResource(this NzbDrone.Core.Queue.Queue model, bool includeGame, bool includeContents)
        {
            var customFormats = model.RemoteContent?.CustomFormats;
            var customFormatScore = model.RemoteContent?.Platform?.PreferenceProfile.CalculateCustomFormatScore(customFormats) ?? 0;

            return new QueueResource
            {
                Id = model.Id,
                GameId = model.Game?.Id,
                ContentIds = model.Contents?.Select(e => e.Id).ToList() ?? [],
                Ports = model.Contents?
                    .GroupBy(e => e.PlatformId)
                    .OrderBy(g => g.Key)
                    .Select(g => new QueuePortResource
                    {
                        PlatformId = g.Key,
                        ContentCount = g.Count(),
                        ContentsWithFilesCount = g.Count(e => e.HasFile)
                    })
                    .ToList() ?? [],
                Game = includeGame && model.Game != null ? model.Game.ToResource() : null,
                Contents = includeContents ? model.Contents?.ToResource() : null,
                Languages = model.Languages,
                Quality = model.Quality,
                Criteria = model.RemoteContent?.ParsedContentInfo?.Criteria,
                CustomFormats = customFormats?.ToResource(false) ?? [],
                CustomFormatScore = customFormatScore,
                Size = model.Size,
                Title = model.Title,
                SizeLeft = model.SizeLeft,
                TimeLeft = model.TimeLeft,
                EstimatedCompletionTime = model.EstimatedCompletionTime,
                Added = model.Added,
                Status = model.Status,
                TrackedDownloadStatus = model.TrackedDownloadStatus,
                TrackedDownloadState = model.TrackedDownloadState,
                StatusMessages = model.StatusMessages,
                ErrorMessage = model.ErrorMessage,
                DownloadId = model.DownloadId,
                Protocol = model.Protocol,
                DownloadClient = model.DownloadClient,
                DownloadClientHasPostImportCategory = model.DownloadClientHasPostImportCategory,
                Indexer = model.Indexer,
                OutputPath = model.OutputPath,
                ContentsWithFilesCount = model.Contents?.Count(e => e.HasFile) ?? 0,
            };
        }

        public static List<QueueResource> ToResource(this IEnumerable<NzbDrone.Core.Queue.Queue> models, bool includeGame, bool includeContent)
        {
            return models.Select((m) => ToResource(m, includeGame, includeContent)).ToList();
        }
    }
}
