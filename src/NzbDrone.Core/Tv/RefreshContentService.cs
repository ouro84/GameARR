using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IRefreshContentService
    {
        void RefreshContentInfo(Game game, IEnumerable<Content> remoteContents);
    }

    public class RefreshContentService : IRefreshContentService
    {
        private readonly IContentService _contentService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public RefreshContentService(IContentService contentService, IEventAggregator eventAggregator, Logger logger)
        {
            _contentService = contentService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void RefreshContentInfo(Game game, IEnumerable<Content> remoteContents)
        {
            _logger.Info("Starting content info refresh for: {0}", game);
            var successCount = 0;
            var failCount = 0;

            var existingContents = _contentService.GetContentByGame(game.Id);
            var ports = game.Ports;
            var hasExisting = existingContents.Any();

            var updateList = new List<Content>();
            var newList = new List<Content>();
            var dupeFreeRemoteContents = remoteContents.DistinctBy(m => new { m.PlatformId, m.ContentNumber }).ToList();

            if (game.SeriesType == SeriesTypes.Anime)
            {
                dupeFreeRemoteContents = MapAbsoluteEpisodeNumbers(dupeFreeRemoteContents);
            }

            var orderedContents = OrderContents(game, dupeFreeRemoteContents).ToList();
            var contentsPerPort = orderedContents.GroupBy(s => s.PlatformId).ToDictionary(g => g.Key, g => g.Count());
            var latestSeason = ports.MaxBy(s => s.PlatformId);

            foreach (var content in orderedContents)
            {
                try
                {
                    var contentToUpdate = existingContents.FirstOrDefault(e => e.PlatformId == content.PlatformId && e.ContentNumber == content.ContentNumber);

                    if (contentToUpdate != null)
                    {
                        existingContents.Remove(contentToUpdate);
                        updateList.Add(contentToUpdate);

                        // Anime series with newly added absolute episode number
                        if (game.SeriesType == SeriesTypes.Anime &&
                            !contentToUpdate.AbsoluteEpisodeNumber.HasValue &&
                            content.AbsoluteEpisodeNumber.HasValue)
                        {
                            contentToUpdate.AbsoluteEpisodeNumberAdded = true;
                        }
                    }
                    else
                    {
                        contentToUpdate = new Content();
                        contentToUpdate.Monitored = GetMonitoredStatus(content, ports, game);
                        newList.Add(contentToUpdate);
                    }

                    contentToUpdate.GameId = game.Id;
                    contentToUpdate.TvdbId = content.TvdbId;
                    contentToUpdate.ContentNumber = content.ContentNumber;
                    contentToUpdate.PlatformId = content.PlatformId;
                    contentToUpdate.AbsoluteEpisodeNumber = content.AbsoluteEpisodeNumber;
                    contentToUpdate.AiredAfterSeasonNumber = content.AiredAfterSeasonNumber;
                    contentToUpdate.AiredBeforeSeasonNumber = content.AiredBeforeSeasonNumber;
                    contentToUpdate.AiredBeforeEpisodeNumber = content.AiredBeforeEpisodeNumber;
                    contentToUpdate.Title = content.Title ?? "TBA";
                    contentToUpdate.Overview = content.Overview;
                    contentToUpdate.AirDate = content.AirDate;
                    contentToUpdate.ReleaseDate = content.ReleaseDate;
                    contentToUpdate.Runtime = content.Runtime;
                    contentToUpdate.FinaleType = content.FinaleType;
                    contentToUpdate.Ratings = content.Ratings;
                    contentToUpdate.Images = content.Images;

                    // TheTVDB has a severe lack of season/series finales, this helps smooth out that limitation so they can be displayed in the UI
                    if (game.Status == GameStatusType.Ended &&
                        contentToUpdate.FinaleType == null &&
                        contentToUpdate.PlatformId > 0 &&
                        contentToUpdate.PlatformId == latestSeason.PlatformId &&
                        contentToUpdate.ContentNumber > 1 &&
                        contentToUpdate.ContentNumber == contentsPerPort[contentToUpdate.PlatformId] &&
                        contentToUpdate.ReleaseDate.HasValue &&
                        contentToUpdate.ReleaseDate.Value.After(DateTime.UtcNow.AddDays(-14)) &&
                        orderedContents.None(e => e.PlatformId == latestSeason.PlatformId && e.FinaleType != null))
                    {
                        contentToUpdate.FinaleType = "series";
                    }

                    successCount++;
                }
                catch (Exception e)
                {
                    _logger.Fatal(e, "An error has occurred while updating content info for game {0}. {1}", game, content);
                    failCount++;
                }
            }

            UnmonitorReaddedContents(game, newList, hasExisting);

            var allContents = new List<Content>();
            allContents.AddRange(newList);
            allContents.AddRange(updateList);

            AdjustMultiEpisodeAirTime(game, allContents);
            AdjustDirectToDvdAirDate(game, allContents);

            _contentService.DeleteMany(existingContents);
            _contentService.UpdateMany(updateList);
            _contentService.InsertMany(newList);

            _eventAggregator.PublishEvent(new ContentInfoRefreshedEvent(game, newList, updateList, existingContents));

            if (failCount != 0)
            {
                _logger.Info("Finished content refresh for game: {0}. Successful: {1} - Failed: {2} ",
                    game.Title,
                    successCount,
                    failCount);
            }
            else
            {
                _logger.Info("Finished content refresh for game: {0}.", game);
            }
        }

        private bool GetMonitoredStatus(Content content, IEnumerable<Port> ports, Game game)
        {
            if (content.ContentNumber == 0 && content.PlatformId != 1)
            {
                return false;
            }

            var port = ports.SingleOrDefault(c => c.PlatformId == content.PlatformId);
            return port == null || port.Monitored;
        }

        private void UnmonitorReaddedContents(Game game, List<Content> contents, bool hasExisting)
        {
            if (game.AddOptions != null)
            {
                return;
            }

            var threshold = DateTime.UtcNow.AddDays(-14);

            var oldContents = contents.Where(e => e.ReleaseDate.HasValue && e.ReleaseDate.Value.Before(threshold)).ToList();

            if (oldContents.Any())
            {
                if (hasExisting)
                {
                    _logger.Warn("Game {0} ({1}) had {2} old contents appear, please check monitored status.", game.TvdbId, game.Title, oldContents.Count);
                }
                else
                {
                    threshold = DateTime.UtcNow.AddDays(-1);

                    foreach (var content in contents)
                    {
                        if (content.ReleaseDate.HasValue && content.ReleaseDate.Value.Before(threshold))
                        {
                            content.Monitored = false;
                        }
                    }

                    _logger.Warn("Game {0} ({1}) had {2} old contents appear, unmonitored released contents to prevent unexpected downloads.", game.TvdbId, game.Title, oldContents.Count);
                }
            }
        }

        private void AdjustMultiEpisodeAirTime(Game game, IEnumerable<Content> allContents)
        {
            var groups = allContents.Where(c => c.ReleaseDate.HasValue)
                                    .GroupBy(e => new { e.PlatformId, e.AirDate })
                                    .Where(g => g.Count() > 1)
                                    .ToList();

            foreach (var group in groups)
            {
                if (group.Key.PlatformId != 0 && group.Count() > 3)
                {
                    _logger.Debug("Not adjusting multi-episode air times for series {0} season {1} since more than 3 episodes 'aired' on the same day", game.Title, group.Key.PlatformId);
                    continue;
                }

                var contentCount = 0;

                foreach (var content in group.OrderBy(e => e.PlatformId).ThenBy(e => e.ContentNumber))
                {
                    content.ReleaseDate = content.ReleaseDate.Value.AddMinutes(game.Runtime * contentCount);
                    contentCount++;
                }
            }
        }

        private void AdjustDirectToDvdAirDate(Game game, IList<Content> allContents)
        {
            if (game.Status == GameStatusType.Ended && allContents.All(v => !v.ReleaseDate.HasValue) && game.FirstAired.HasValue)
            {
                foreach (var content in allContents)
                {
                    content.ReleaseDate = game.FirstAired;
                    content.AirDate = game.FirstAired.Value.ToString("yyyy-MM-dd");
                }
            }
        }

        private List<Content> MapAbsoluteEpisodeNumbers(List<Content> remoteContents)
        {
            // Return all episodes with no abs number, but distinct for those with abs number
            return remoteContents.Where(e => e.AbsoluteEpisodeNumber.HasValue)
                                 .OrderByDescending(e => e.PlatformId)
                                 .DistinctBy(e => e.AbsoluteEpisodeNumber.Value)
                                 .Concat(remoteContents.Where(e => !e.AbsoluteEpisodeNumber.HasValue))
                                 .ToList();
        }

        private IEnumerable<Content> OrderContents(Game game, List<Content> contents)
        {
            if (game.SeriesType == SeriesTypes.Anime)
            {
                var withAbs = contents.Where(e => e.AbsoluteEpisodeNumber.HasValue)
                                      .OrderBy(e => e.AbsoluteEpisodeNumber);

                var withoutAbs = contents.Where(e => !e.AbsoluteEpisodeNumber.HasValue)
                                         .OrderBy(e => e.PlatformId)
                                         .ThenBy(e => e.ContentNumber);

                return withAbs.Concat(withoutAbs);
            }

            return contents.OrderBy(e => e.PlatformId).ThenBy(e => e.ContentNumber);
        }
    }
}
