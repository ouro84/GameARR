using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.GameStats
{
    public interface IGameStatisticsService
    {
        List<GameStatistics> GameStatistics();
        GameStatistics GameStatistics(int gameId);
    }

    public class GameStatisticsService : IGameStatisticsService
    {
        private readonly IGameStatisticsRepository _gameStatisticsRepository;

        public GameStatisticsService(IGameStatisticsRepository gameStatisticsRepository)
        {
            _gameStatisticsRepository = gameStatisticsRepository;
        }

        public List<GameStatistics> GameStatistics()
        {
            var portStatistics = _gameStatisticsRepository.GameStatistics();

            return portStatistics
                .GroupBy(s => s.GameId)
                .Select(s => MapGameStatistics(s.ToList()))
                .ToList();
        }

        public GameStatistics GameStatistics(int gameId)
        {
            var stats = _gameStatisticsRepository.GameStatistics(gameId);

            if (stats == null || stats.Count == 0)
            {
                return new GameStatistics();
            }

            return MapGameStatistics(stats);
        }

        private GameStatistics MapGameStatistics(List<PortStatistics> portStatistics)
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
                ContentFileQualities = portStatistics.SelectMany(s => s.ContentFileQualities).Distinct().ToList()
            };

            var nextAiring = portStatistics.Where(s => s.NextAiring != null).MinBy(s => s.NextAiring);
            var previousAiring = portStatistics.Where(s => s.PreviousAiring != null).MaxBy(s => s.PreviousAiring);

            gameStatistics.NextAiring = nextAiring?.NextAiring;
            gameStatistics.PreviousAiring = previousAiring?.PreviousAiring;

            return gameStatistics;
        }
    }
}
