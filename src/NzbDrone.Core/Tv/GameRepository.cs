using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Tv
{
    public interface IGameRepository : IBasicRepository<Game>
    {
        bool SeriesPathExists(string path);
        List<Game> FindAllByTitle(string cleanTitle);
        List<Game> FindAllByTitle(string cleanTitle, int year);
        List<Game> FindByTitleInexact(string cleanTitle);
        Game FindByTvdbId(int tvdbId);
        List<Game> FindByTvRageId(int tvRageId);
        List<Game> FindByImdbId(string imdbId);
        List<Game> FindByTmdbId(int tmdbId);
        Game FindByPath(string path);
        List<Game> FindByIds(List<int> ids);
        List<Game> FindByStatus(SeriesStatusType status);
        Dictionary<int, int> AllSeriesTvdbIds();
        Dictionary<int, string> AllSeriesPaths();
        Dictionary<int, List<int>> AllSeriesTags();
        Dictionary<int, int> AllSeriesQualityProfiles();
    }

    public class GameRepository : BasicRepository<Game>, IGameRepository
    {
        public GameRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public bool SeriesPathExists(string path)
        {
            return Query(c => c.Path == path).Any();
        }

        public List<Game> FindAllByTitle(string cleanTitle)
        {
            cleanTitle = cleanTitle.ToLowerInvariant();

            var series = Query(s => s.CleanOriginalTitle == cleanTitle || s.CleanTitle == cleanTitle)
                                        .ToList();

            return PreferCleanTitleMatches(series, cleanTitle);
        }

        public List<Game> FindAllByTitle(string cleanTitle, int year)
        {
            cleanTitle = cleanTitle.ToLowerInvariant();

            var series = Query(s => (s.CleanOriginalTitle == cleanTitle || s.CleanTitle == cleanTitle) && s.Year == year).ToList();

            return PreferCleanTitleMatches(series, cleanTitle);
        }

        public List<Game> FindByTitleInexact(string cleanTitle)
        {
            var builder = Builder().Where($"(instr(@cleanTitle, \"Series\".\"CleanOriginalTitle\") OR instr(@cleanTitle, \"Series\".\"CleanTitle\"))", new { cleanTitle = cleanTitle });

            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                builder = Builder().Where($"((strpos(@cleanTitle, \"Series\".\"CleanOriginalTitle\") > 0) OR (strpos(@cleanTitle, \"Series\".\"CleanTitle\") > 0))", new { cleanTitle = cleanTitle });
            }

            return Query(builder).ToList();
        }

        public Game FindByTvdbId(int tvdbId)
        {
            return Query(s => s.TvdbId == tvdbId).SingleOrDefault();
        }

        public List<Game> FindByTvRageId(int tvRageId)
        {
            return Query(s => s.TvRageId == tvRageId).ToList();
        }

        public List<Game> FindByImdbId(string imdbId)
        {
            return Query(s => s.ImdbId == imdbId).ToList();
        }

        public List<Game> FindByTmdbId(int tmdbId)
        {
            return Query(s => s.TmdbId == tmdbId).ToList();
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

        public List<Game> FindByStatus(SeriesStatusType status)
        {
            return Query(s => s.Status == status);
        }

        public Dictionary<int, int> AllSeriesTvdbIds()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"TvdbId\" AS Value FROM \"Series\"";
                return conn.Query<KeyValuePair<int, int>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, string> AllSeriesPaths()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"Path\" AS Value FROM \"Series\"";
                return conn.Query<KeyValuePair<int, string>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, List<int>> AllSeriesTags()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"Tags\" AS Value FROM \"Series\" WHERE \"Tags\" IS NOT NULL";
                return conn.Query<KeyValuePair<int, List<int>>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, int> AllSeriesQualityProfiles()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"QualityProfileId\" AS Value FROM \"Series\"";
                return conn.Query<KeyValuePair<int, int>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        private List<Game> PreferCleanTitleMatches(List<Game> series, string cleanTitle)
        {
            if (series.Count <= 1)
            {
                return series;
            }

            var exactMatches = series.Where(s => s.CleanTitle == cleanTitle).ToList();

            return exactMatches.Count > 0 ? exactMatches : series;
        }
    }
}
