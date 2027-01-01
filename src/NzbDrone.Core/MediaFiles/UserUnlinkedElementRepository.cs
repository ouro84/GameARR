using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUserUnlinkedElementRepository : IBasicRepository<UserUnlinkedElement>
    {
        List<UserUnlinkedElement> GetByPlatform(int platformId);
    }

    public class UserUnlinkedElementRepository : BasicRepository<UserUnlinkedElement>, IUserUnlinkedElementRepository
    {
        public UserUnlinkedElementRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<UserUnlinkedElement> GetByPlatform(int platformId)
        {
            return Query(e => e.PlatformId == platformId).ToList();
        }
    }
}
