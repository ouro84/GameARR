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
                var cleanTitle = s.Title.CleanGameTitle();
                var unclean = s.AlternativeTitles.Where(t => t.CleanTitle != t.Title.CleanGameTitle()).ToList();

                if (s.CleanTitle != cleanTitle || unclean.Any())
                {
                    s.CleanTitle = cleanTitle;
                    unclean.ForEach(t => t.CleanTitle = t.Title.CleanGameTitle());
                    _gameRepository.Update(s);
                }
            });
        }
    }
}
