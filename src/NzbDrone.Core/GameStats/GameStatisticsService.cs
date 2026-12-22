using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.GameStats
{
    public interface IGameStatisticsService
    {
        List<GameStatistics> GameStatistics();
        GameStatistics GameStatistics(int gameId, int qualityProfileId);
    }

    public class GameStatisticsService : IGameStatisticsService
    {
        private readonly IGameStatisticsRepository _gameStatisticsRepository;
        private readonly IGameService _gameService;
        private readonly IQualityProfileService _qualityProfileService;

        public GameStatisticsService(IGameStatisticsRepository gameStatisticsRepository,
                                     IGameService gameService,
                                     IQualityProfileService qualityProfileService)
        {
            _gameStatisticsRepository = gameStatisticsRepository;
            _gameService = gameService;
            _qualityProfileService = qualityProfileService;
        }

        public List<GameStatistics> GameStatistics()
        {
            var portStatistics = _gameStatisticsRepository.GameStatistics();
            var gameProfiles = _gameService.GetAllGameQualityProfiles();
            var profiles = _qualityProfileService.All().ToDictionary(p => p.Id);

            return portStatistics
                .GroupBy(s => s.GameId)
                .Select(s =>
                {
                    var profileId = gameProfiles.GetValueOrDefault(s.Key);
                    profiles.TryGetValue(profileId, out var profile);
                    return MapGameStatistics(s.ToList(), profile);
                })
                .ToList();
        }

        public GameStatistics GameStatistics(int gameId, int qualityProfileId)
        {
            var stats = _gameStatisticsRepository.GameStatistics(gameId);

            if (stats == null || stats.Count == 0)
            {
                return new GameStatistics();
            }

            var profile = _qualityProfileService.Get(qualityProfileId);

            return MapGameStatistics(stats, profile);
        }

        private GameStatistics MapGameStatistics(List<PortStatistics> portStatistics, QualityProfile profile)
        {
            var gameStatistics = new GameStatistics
            {
                PortStatistics = portStatistics,
                GameId = portStatistics.First().GameId,
                ContentFileCount = portStatistics.Sum(s => s.ContentFileCount),
                ContentCount = portStatistics.Sum(s => s.ContentCount),
                TotalContentCount = portStatistics.Sum(s => s.TotalContentCount),
                MonitoredContentCount = portStatistics.Sum(s => s.MonitoredContentCount),
                SizeOnDisk = portStatistics.Sum(s => s.SizeOnDisk),
                ReleaseGroups = portStatistics.SelectMany(s => s.ReleaseGroups).Distinct().ToList(),
                ReleaseTypes = portStatistics.SelectMany(s => s.ReleaseTypes).Distinct().OrderBy(s => s).ToList(),
                ContentFileQualities = SortQualities(portStatistics.SelectMany(s => s.ContentFileQualities).Distinct().ToList(), profile)
            };

            var nextAiring = portStatistics.Where(s => s.NextAiring != null).MinBy(s => s.NextAiring);
            var previousAiring = portStatistics.Where(s => s.PreviousAiring != null).MaxBy(s => s.PreviousAiring);
            var lastAired = portStatistics.Where(s => s.LastAired != null).MaxBy(s => s.LastAired);

            gameStatistics.NextAiring = nextAiring?.NextAiring;
            gameStatistics.PreviousAiring = previousAiring?.PreviousAiring;
            gameStatistics.LastAired = lastAired?.LastAired;

            return gameStatistics;
        }

        private static List<Quality> SortQualities(List<Quality> qualities, QualityProfile profile)
        {
            if (profile == null)
            {
                return qualities;
            }

            return qualities.OrderBy(q => profile.GetIndex(q.Id).Index).ToList();
        }
    }
}
