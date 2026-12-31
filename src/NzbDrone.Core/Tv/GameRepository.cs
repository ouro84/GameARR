using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Tv
{
    public interface IGameRepository : IBasicRepository<Game>
    {
        bool GamePathExists(string path);
        List<Game> FindAllByTitle(string cleanTitle);
        List<Game> FindAllByTitlePrefix(string cleanTitle);
        List<Game> FindAllByAlternativeTitlePrefix(string cleanTitle);
        Game FindByIgdbId(int igdbId);
        Game FindByPath(string path);
        List<Game> FindByIds(List<int> ids);
        List<Game> FindByStatus(GameStatusType status);
        Dictionary<int, int> AllGameIgdbIds();
        Dictionary<int, string> AllGamePaths();
        Dictionary<int, List<int>> AllGameTags();
        Dictionary<int, int> AllGameQualityProfiles();
    }

    public class GameRepository : BasicRepository<Game>, IGameRepository
    {
        public GameRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public bool GamePathExists(string path)
        {
            return Query(c => c.Path == path).Any();
        }

        public List<Game> FindAllByTitle(string cleanTitle)
        {
            cleanTitle = cleanTitle.ToLowerInvariant();

            return Query(s => s.CleanTitle == cleanTitle);
        }

        public List<Game> FindAllByTitlePrefix(string cleanTitle)
        {
            return Query(s => s.CleanTitle.StartsWith(cleanTitle));
        }

        public List<Game> FindAllByAlternativeTitlePrefix(string cleanTitle)
        {
            return Query(Builder().Where(
                "EXISTS (SELECT 1 FROM json_each(\"Games\".\"AlternativeTitles\") WHERE json_extract(json_each.value, '$.cleanTitle') LIKE @cleanTitle || '%')",
                new { cleanTitle }));
        }

        public Game FindByIgdbId(int igdbId)
        {
            return Query(s => s.IgdbId == igdbId).SingleOrDefault();
        }

        public Game FindByPath(string path)
        {
            return Query(s => s.Path == path)
                        .FirstOrDefault();
        }

        public List<Game> FindByIds(List<int> ids)
        {
            return Query(s => ids.Contains(s.Id));
        }

        public List<Game> FindByStatus(GameStatusType status)
        {
            return Query(s => s.Status == status);
        }

        public Dictionary<int, int> AllGameIgdbIds()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"IgdbId\" AS Value FROM \"Games\"";
                return conn.Query<KeyValuePair<int, int>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, string> AllGamePaths()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"Path\" AS Value FROM \"Games\"";
                return conn.Query<KeyValuePair<int, string>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, List<int>> AllGameTags()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"Tags\" AS Value FROM \"Games\" WHERE \"Tags\" IS NOT NULL";
                return conn.Query<KeyValuePair<int, List<int>>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, int> AllGameQualityProfiles()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"QualityProfileId\" AS Value FROM \"Games\"";
                return conn.Query<KeyValuePair<int, int>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }
    }
}
