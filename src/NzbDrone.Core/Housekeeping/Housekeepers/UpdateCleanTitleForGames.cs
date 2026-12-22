using System.Linq;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class UpdateCleanTitleForGames : IHousekeepingTask
    {
        private readonly IGameRepository _gameRepository;

        public UpdateCleanTitleForGames(IGameRepository gameRepository)
        {
            _gameRepository = gameRepository;
        }

        public void Clean()
        {
            var games = _gameRepository.All().ToList();

            games.ForEach(s =>
            {
                var cleanTitle = s.Title.CleanSeriesTitle();
                if (s.CleanTitle != cleanTitle)
                {
                    s.CleanTitle = cleanTitle;
                    _gameRepository.Update(s);
                }
            });
        }
    }
}
