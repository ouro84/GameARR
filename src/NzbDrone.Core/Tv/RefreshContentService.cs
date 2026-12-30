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
            var lastNumbers = existingContents.GroupBy(c => c.PlatformId).ToDictionary(g => g.Key, g => g.Max(c => c.ContentNumber));

            // New contents take their number in this order
            var orderedContents = remoteContents
                .DistinctBy(c => new { c.PlatformId, IgdbId = IsBaseGame(c) ? 0 : c.IgdbId })
                .OrderBy(c => c.PlatformId)
                .ThenByDescending(IsBaseGame)
                .ThenBy(c => c.ReleaseDate ?? DateTime.MaxValue)
                .ThenBy(c => c.IgdbId)
                .ToList();

            foreach (var content in orderedContents)
            {
                try
                {
                    var contentToUpdate = FindExisting(existingContents, content);

                    if (contentToUpdate != null)
                    {
                        existingContents.Remove(contentToUpdate);
                        updateList.Add(contentToUpdate);
                    }
                    else
                    {
                        contentToUpdate = new Content();
                        contentToUpdate.Monitored = GetMonitoredStatus(content, ports);
                        contentToUpdate.ContentNumber = IsBaseGame(content) ? Content.BaseGameNumber : NextNumber(lastNumbers, content.PlatformId);
                        newList.Add(contentToUpdate);
                    }

                    contentToUpdate.GameId = game.Id;
                    contentToUpdate.IgdbId = content.IgdbId;
                    contentToUpdate.PlatformId = content.PlatformId;
                    contentToUpdate.Title = content.Title ?? "TBA";
                    contentToUpdate.Overview = content.Overview;
                    contentToUpdate.ReleaseDate = content.ReleaseDate;
                    contentToUpdate.Runtime = content.Runtime;
                    contentToUpdate.Ratings = content.Ratings;
                    contentToUpdate.Images = content.Images;

                    successCount++;
                }
                catch (Exception e)
                {
                    _logger.Fatal(e, "An error has occurred while updating content info for game {0}. {1}", game, content);
                    failCount++;
                }
            }

            UnmonitorReaddedContents(game, newList, hasExisting);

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

        private static bool IsBaseGame(Content content)
        {
            return content.ContentNumber == Content.BaseGameNumber;
        }

        // Another entry can bring the platform of the base game, which stays the same content
        private static Content FindExisting(List<Content> existingContents, Content content)
        {
            return existingContents.FirstOrDefault(e =>
                e.PlatformId == content.PlatformId &&
                IsBaseGame(e) == IsBaseGame(content) &&
                (IsBaseGame(e) || e.IgdbId == content.IgdbId));
        }

        // Files are named after the number: a content keeps it, and nothing inserted later moves it
        private static int NextNumber(Dictionary<int, int> lastNumbers, int platformId)
        {
            var number = Math.Max(lastNumbers.GetValueOrDefault(platformId), Content.BaseGameNumber) + 1;
            lastNumbers[platformId] = number;

            return number;
        }

        // v1 only downloads base games: a monitored DLC would stay missing forever
        private bool GetMonitoredStatus(Content content, IEnumerable<Port> ports)
        {
            if (!IsBaseGame(content))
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
                    _logger.Warn("Game {0} ({1}) had {2} old contents appear, please check monitored status.", game.IgdbId, game.Title, oldContents.Count);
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

                    _logger.Warn("Game {0} ({1}) had {2} old contents appear, unmonitored released contents to prevent unexpected downloads.", game.IgdbId, game.Title, oldContents.Count);
                }
            }
        }
    }
}
