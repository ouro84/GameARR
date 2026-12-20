using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaCover
{
    public interface IMapCoversToLocal
    {
        void ConvertToLocalUrls(int seriesId, IEnumerable<MediaCover> covers, DateTime? added = null);
        string GetCoverPath(int seriesId, MediaCoverTypes coverType);
    }

    public class MediaCoverService :
        IHandleAsync<GameUpdatedEvent>,
        IHandleAsync<GameDeletedEvent>,
        IMapCoversToLocal
    {
        private readonly IMediaCoverProxy _mediaCoverProxy;
        private readonly IHttpClient _httpClient;
        private readonly IDiskProvider _diskProvider;
        private readonly ICoverExistsSpecification _coverExistsSpecification;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        private readonly ICached<bool> _coverExistsCache;
        private readonly string _coverRootFolder;

        private static readonly TimeSpan CoverExistsCheckWindow = TimeSpan.FromDays(1);

        public MediaCoverService(IMediaCoverProxy mediaCoverProxy,
                                 IHttpClient httpClient,
                                 IDiskProvider diskProvider,
                                 IAppFolderInfo appFolderInfo,
                                 ICoverExistsSpecification coverExistsSpecification,
                                 IConfigFileProvider configFileProvider,
                                 IEventAggregator eventAggregator,
                                 ICacheManager cacheManager,
                                 Logger logger)
        {
            _mediaCoverProxy = mediaCoverProxy;
            _httpClient = httpClient;
            _diskProvider = diskProvider;
            _coverExistsSpecification = coverExistsSpecification;
            _configFileProvider = configFileProvider;
            _eventAggregator = eventAggregator;
            _logger = logger;

            _coverExistsCache = cacheManager.GetCache<bool>(GetType(), "coverExists");
            _coverRootFolder = appFolderInfo.GetMediaCoverPath();
        }

        public string GetCoverPath(int seriesId, MediaCoverTypes coverType)
        {
            return Path.Combine(GetSeriesCoverPath(seriesId), coverType.ToString().ToLowerInvariant() + GetExtension(coverType));
        }

        public void ConvertToLocalUrls(int seriesId, IEnumerable<MediaCover> covers, DateTime? added = null)
        {
            if (seriesId == 0)
            {
                // Series isn't in Sonarr yet, map via a proxy to circumvent referrer issues
                foreach (var mediaCover in covers)
                {
                    mediaCover.Url = _mediaCoverProxy.RegisterUrl(mediaCover.RemoteUrl);
                }
            }
            else
            {
                foreach (var mediaCover in covers)
                {
                    if (mediaCover.CoverType == MediaCoverTypes.Unknown)
                    {
                        continue;
                    }

                    mediaCover.Url = _configFileProvider.UrlBase + @"/MediaCover/" + seriesId + "/" + mediaCover.CoverType.ToString().ToLowerInvariant() + GetExtension(mediaCover.CoverType);

                    if (mediaCover.RemoteUrl.IsNotNullOrWhiteSpace() && CoverExists(seriesId, mediaCover.CoverType, added))
                    {
                        mediaCover.Url += "?h=" + mediaCover.RemoteUrl.SHA256Hash()[..20];
                    }
                }
            }
        }

        private bool CoverExists(int seriesId, MediaCoverTypes coverType, DateTime? added)
        {
            if (!IsRecentlyAdded(added))
            {
                return true;
            }

            var filePath = GetCoverPath(seriesId, coverType);

            return _coverExistsCache.Get(filePath, () => _diskProvider.FileExists(filePath));
        }

        private static bool IsRecentlyAdded(DateTime? added)
        {
            return added > DateTime.UtcNow - CoverExistsCheckWindow;
        }

        private void RemoveCoverExistsCache(Game series)
        {
            foreach (var cover in series.Images)
            {
                _coverExistsCache.Remove(GetCoverPath(series.Id, cover.CoverType));
            }
        }

        private string GetSeriesCoverPath(int seriesId)
        {
            return Path.Combine(_coverRootFolder, seriesId.ToString());
        }

        private bool EnsureCovers(Game series)
        {
            var updated = false;

            foreach (var cover in series.Images)
            {
                if (cover.CoverType == MediaCoverTypes.Unknown)
                {
                    continue;
                }

                var fileName = GetCoverPath(series.Id, cover.CoverType);

                try
                {
                    var alreadyExists = _coverExistsSpecification.AlreadyExists(cover.RemoteUrl, fileName);

                    if (!alreadyExists)
                    {
                        DownloadCover(series, cover);
                        updated = true;
                    }

                    if (IsRecentlyAdded(series.Added))
                    {
                        _coverExistsCache.Set(fileName, true);
                    }
                }
                catch (HttpException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", series, e.Message);
                }
                catch (WebException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", series, e.Message);
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't download media cover for {0}", series);
                }
            }

            return updated;
        }

        private void DownloadCover(Game series, MediaCover cover)
        {
            var fileName = GetCoverPath(series.Id, cover.CoverType);

            _logger.Info("Downloading {0} for {1} {2}", cover.CoverType, series, cover.RemoteUrl);
            _httpClient.DownloadFile(cover.RemoteUrl, fileName);
        }

        private static string GetExtension(MediaCoverTypes coverType)
        {
            return coverType switch
            {
                MediaCoverTypes.Clearlogo => ".png",
                _ => ".jpg"
            };
        }

        public void HandleAsync(GameUpdatedEvent message)
        {
            var updated = EnsureCovers(message.Game);

            _eventAggregator.PublishEvent(new MediaCoversUpdatedEvent(message.Game, updated));
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            foreach (var series in message.Games)
            {
                RemoveCoverExistsCache(series);

                var path = GetSeriesCoverPath(series.Id);
                if (_diskProvider.FolderExists(path))
                {
                    _diskProvider.DeleteFolder(path, true);
                }
            }
        }
    }
}
