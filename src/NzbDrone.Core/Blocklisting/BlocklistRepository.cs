using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Blocklisting
{
    public interface IBlocklistRepository : IBasicRepository<Blocklist>
    {
        List<Blocklist> BlocklistedByTitle(int gameId, string sourceTitle);
        List<Blocklist> BlocklistedByTorrentInfoHash(int gameId, string torrentInfoHash);
        List<Blocklist> BlocklistedByGame(int gameId);
        void DeleteForGameIds(List<int> gameIds);
    }

    public class BlocklistRepository : BasicRepository<Blocklist>, IBlocklistRepository
    {
        public BlocklistRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<Blocklist> BlocklistedByTitle(int gameId, string sourceTitle)
        {
            return Query(e => e.GameId == gameId && e.SourceTitle.Contains(sourceTitle));
        }

        public List<Blocklist> BlocklistedByTorrentInfoHash(int gameId, string torrentInfoHash)
        {
            return Query(e => e.GameId == gameId && e.TorrentInfoHash.Contains(torrentInfoHash));
        }

        public List<Blocklist> BlocklistedByGame(int gameId)
        {
            return Query(b => b.GameId == gameId);
        }

        public void DeleteForGameIds(List<int> gameIds)
        {
            Delete(x => gameIds.Contains(x.GameId));
        }

        protected override SqlBuilder PagedBuilder() => Builder()
            .Join<Blocklist, Game>((b, m) => b.GameId == m.Id);

        protected override IEnumerable<Blocklist> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<Blocklist, Game>(builder, (blocklist, game) =>
            {
                blocklist.Game = game;
                return blocklist;
            });
    }
}
