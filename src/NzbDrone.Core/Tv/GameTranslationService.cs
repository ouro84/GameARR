using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IGameTranslationService
    {
        List<GameTranslation> GetTranslations();
        List<GameTranslation> GetTranslations(int gameId);
        List<GameTranslation> UpdateTranslations(int gameId, List<GameTranslation> translations);
    }

    public class GameTranslationService : IGameTranslationService, IHandleAsync<GameDeletedEvent>
    {
        private readonly IGameTranslationRepository _gameTranslationRepository;
        private readonly Logger _logger;

        public GameTranslationService(IGameTranslationRepository gameTranslationRepository, Logger logger)
        {
            _gameTranslationRepository = gameTranslationRepository;
            _logger = logger;
        }

        public List<GameTranslation> GetTranslations()
        {
            return _gameTranslationRepository.All().ToList();
        }

        public List<GameTranslation> GetTranslations(int gameId)
        {
            return _gameTranslationRepository.GetTranslations(gameId);
        }

        public List<GameTranslation> UpdateTranslations(int gameId, List<GameTranslation> translations)
        {
            var toAdd = new List<GameTranslation>();
            var toUpdate = new List<GameTranslation>();
            var existing = GetTranslations(gameId);

            translations.ForEach(translation =>
            {
                var existingTranslation = existing.FirstOrDefault(e => e.Language == translation.Language);

                translation.GameId = gameId;

                if (existingTranslation == null)
                {
                    toAdd.Add(translation);
                }
                else
                {
                    translation.Id = existingTranslation.Id;

                    toUpdate.Add(translation);
                    existing.Remove(existingTranslation);
                }
            });

            _gameTranslationRepository.InsertMany(toAdd);
            _gameTranslationRepository.UpdateMany(toUpdate);
            _gameTranslationRepository.DeleteMany(existing);

            return translations;
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            _gameTranslationRepository.DeleteTranslations(message.Games.Select(s => s.Id).ToList());
        }
    }
}
