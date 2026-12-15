using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Tv
{
    public interface IGameTranslationRepository : IBasicRepository<GameTranslation>
    {
        List<GameTranslation> GetTranslations(int seriesId);
        void DeleteTranslations(List<int> seriesIds);
    }

    public class GameTranslationRepository : BasicRepository<GameTranslation>, IGameTranslationRepository
    {
        public GameTranslationRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<GameTranslation> GetTranslations(int seriesId)
        {
            return Query(c => c.SeriesId == seriesId);
        }

        public void DeleteTranslations(List<int> seriesIds)
        {
            Delete(t => seriesIds.Contains(t.SeriesId));
        }
    }
}
