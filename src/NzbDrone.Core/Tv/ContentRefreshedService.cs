using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IContentRefreshedService
    {
        void Search(Game game);
    }

    public class ContentRefreshedService : IContentRefreshedService, IHandle<ContentInfoRefreshedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IContentService _contentService;
        private readonly Logger _logger;
        private readonly ICached<List<int>> _searchCache;

        public ContentRefreshedService(ICacheManager cacheManager,
                                   IManageCommandQueue commandQueueManager,
                                   IContentService contentService,
                                   Logger logger)
        {
            _commandQueueManager = commandQueueManager;
            _contentService = contentService;
            _logger = logger;
            _searchCache = cacheManager.GetCache<List<int>>(GetType());
        }

        public void Search(Game game)
        {
            var previouslyAired = _searchCache.Find(game.Id.ToString());

            if (previouslyAired != null && previouslyAired.Any())
            {
                var missing = previouslyAired.Select(e => _contentService.GetContent(e)).Where(e => !e.HasFile).ToList();

                if (missing.Any())
                {
                    _logger.Info("Searching for {MissingCount} episodes from '{SeriesTitle}' that were recently added or had absolute episode number added", missing.Count, game.Title);
                    _commandQueueManager.Push(new EpisodeSearchCommand(missing.Select(e => e.Id).ToList()));
                }
            }

            _searchCache.Remove(game.Id.ToString());
        }

        public void Handle(ContentInfoRefreshedEvent message)
        {
            if (message.Game.AddOptions == null)
            {
                var toSearch = new List<int>();

                if (!message.Game.Monitored)
                {
                    _logger.Debug("Game is not monitored");
                    return;
                }

                var previouslyAired = message.Added.Where(a =>
                        a.ReleaseDate.HasValue &&
                        a.ReleaseDate.Value.Between(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow.AddDays(1)) &&
                        a.Monitored)
                    .Select(e => e.Id)
                    .ToList();

                if (previouslyAired.Empty())
                {
                    _logger.Debug("Newly added contents all release in the future");
                }

                toSearch.AddRange(previouslyAired);

                var absoluteEpisodeNumberAdded = message.Updated.Where(a =>
                        a.AbsoluteEpisodeNumberAdded &&
                        a.ReleaseDate.HasValue &&
                        a.ReleaseDate.Value.Between(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow.AddDays(1)) &&
                        a.Monitored)
                    .Select(e => e.Id)
                    .ToList();

                if (absoluteEpisodeNumberAdded.Empty())
                {
                    _logger.Debug("No updated episodes recently aired and had absolute episode number added");
                }

                toSearch.AddRange(absoluteEpisodeNumberAdded);

                if (toSearch.Any())
                {
                    _searchCache.Set(message.Game.Id.ToString(), toSearch.Distinct().ToList());
                }
            }
        }
    }
}
