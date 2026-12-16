using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Tv
{
    public interface IGameTranslationRepository : IBasicRepository<GameTranslation>
    {
        List<GameTranslation> GetTranslations(int gameId);
        void DeleteTranslations(List<int> gameIds);
    }

    public class GameTranslationRepository : BasicRepository<GameTranslation>, IGameTranslationRepository
    {
        public GameTranslationRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<GameTranslation> GetTranslations(int gameId)
        {
            return Query(c => c.GameId == gameId);
        }

        public void DeleteTranslations(List<int> gameIds)
        {
            Delete(t => gameIds.Contains(t.GameId));
        }
    }
}
