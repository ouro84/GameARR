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
        List<GameTranslation> GetTranslations(int seriesId);
        List<GameTranslation> UpdateTranslations(int seriesId, List<GameTranslation> translations);
    }

    public class GameTranslationService : IGameTranslationService, IHandleAsync<GameDeletedEvent>
    {
        private readonly IGameTranslationRepository _seriesTranslationRepository;
        private readonly Logger _logger;

        public GameTranslationService(IGameTranslationRepository seriesTranslationRepository, Logger logger)
        {
            _seriesTranslationRepository = seriesTranslationRepository;
            _logger = logger;
        }

        public List<GameTranslation> GetTranslations()
        {
            return _seriesTranslationRepository.All().ToList();
        }

        public List<GameTranslation> GetTranslations(int seriesId)
        {
            return _seriesTranslationRepository.GetTranslations(seriesId);
        }

        public List<GameTranslation> UpdateTranslations(int seriesId, List<GameTranslation> translations)
        {
            var toAdd = new List<GameTranslation>();
            var toUpdate = new List<GameTranslation>();
            var existing = GetTranslations(seriesId);

            translations.ForEach(translation =>
            {
                var existingTranslation = existing.FirstOrDefault(e => e.Language == translation.Language);

                translation.SeriesId = seriesId;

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

            _seriesTranslationRepository.InsertMany(toAdd);
            _seriesTranslationRepository.UpdateMany(toUpdate);
            _seriesTranslationRepository.DeleteMany(existing);

            return translations;
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            _seriesTranslationRepository.DeleteTranslations(message.Series.Select(s => s.Id).ToList());
        }
    }
}
