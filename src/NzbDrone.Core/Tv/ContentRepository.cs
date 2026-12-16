using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using NLog;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Tv
{
    public interface IContentRepository : IBasicRepository<Content>
    {
        Content Find(int gameId, int port, int contentNumber);
        Content Find(int gameId, int absoluteEpisodeNumber);
        List<Content> Find(int gameId, string date);
        List<Content> GetContents(int gameId);
        List<Content> GetContents(int gameId, int platformId);
        List<Content> GetContentsByGameIds(List<int> gameIds);
        List<Content> GetContentByFileId(int fileId);
        List<Content> ContentsWithFiles(int gameId);
        PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, bool includeSpecials, HashSet<int> gameTags = null);
        PagingSpec<Content> ContentsWhereCutoffUnmet(PagingSpec<Content> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> gameTags = null, List<int> quality = null);
        List<Content> ContentsBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials);
        void SetMonitoredFlat(Content content, bool monitored);
        void SetMonitoredByPort(int gameId, int platformId, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        List<int> SetMonitored(int gameId, MonitorTypes monitor, int firstSeason, int lastSeason);
        void SetFileId(Content content, int fileId);
        void ClearFileId(Content content, bool unmonitor);
    }

    public class ContentRepository : BasicRepository<Content>, IContentRepository
    {
        private readonly Logger _logger;

        public ContentRepository(IMainDatabase database, IEventAggregator eventAggregator, Logger logger)
            : base(database, eventAggregator)
        {
            _logger = logger;
        }

        protected override IEnumerable<Content> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<Content, Game>(builder, (content, game) =>
            {
                content.Game = game;
                return content;
            });

        public Content Find(int gameId, int port, int contentNumber)
        {
            return Query(s => s.GameId == gameId && s.PlatformId == port && s.ContentNumber == contentNumber)
                               .SingleOrDefault();
        }

        public Content Find(int gameId, int absoluteEpisodeNumber)
        {
            return Query(s => s.GameId == gameId && s.AbsoluteEpisodeNumber == absoluteEpisodeNumber)
                        .SingleOrDefault();
        }

        public List<Content> Find(int gameId, string date)
        {
            return Query(s => s.GameId == gameId && s.AirDate == date).ToList();
        }

        public List<Content> GetContents(int gameId)
        {
            return Query(s => s.GameId == gameId).ToList();
        }

        public List<Content> GetContents(int gameId, int platformId)
        {
            return Query(s => s.GameId == gameId && s.PlatformId == platformId).ToList();
        }

        public List<Content> GetContentsByGameIds(List<int> gameIds)
        {
            return Query(s => gameIds.Contains(s.GameId)).ToList();
        }

        public List<Content> GetContentByFileId(int fileId)
        {
            return Query(e => e.EpisodeFileId == fileId).ToList();
        }

        public List<Content> ContentsWithFiles(int gameId)
        {
            var builder = Builder()
                .Join<Content, EpisodeFile>((e, ef) => e.EpisodeFileId == ef.Id)
                .Where<Content>(e => e.GameId == gameId);

            return _database.QueryJoined<Content, EpisodeFile>(
                builder,
                (content, episodeFile) =>
                {
                    content.EpisodeFile = episodeFile;
                    return content;
                }).ToList();
        }

        public PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, bool includeSpecials, HashSet<int> gameTags = null)
        {
            var currentTime = DateTime.UtcNow;
            var startingPlatformId = 1;

            if (includeSpecials)
            {
                startingPlatformId = 0;
            }

            pagingSpec.Records = GetPagedRecords(ContentsWithoutFilesBuilder(currentTime, startingPlatformId, gameTags), pagingSpec, PagedQuery);
            pagingSpec.TotalRecords = GetPagedRecordCount(ContentsWithoutFilesBuilder(currentTime, startingPlatformId, gameTags).SelectCountDistinct<Content>(x => x.Id), pagingSpec);

            return pagingSpec;
        }

        public PagingSpec<Content> ContentsWhereCutoffUnmet(PagingSpec<Content> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> gameTags = null, List<int> quality = null)
        {
            var startingPlatformId = includeSpecials ? 0 : 1;
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "MAX(COALESCE(\"r\".\"Score\", -1))" : null;

            pagingSpec.Records = GetPagedRecords(ContentsWhereCutoffUnmetBuilder(qualitiesBelowCutoff, startingPlatformId, gameTags, quality, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(Content))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(ContentsWhereCutoffUnmetBuilder(qualitiesBelowCutoff, startingPlatformId, gameTags, quality, sortingByQuality).Select(typeof(Content)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        public List<Content> ContentsBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials)
        {
            var builder = Builder().Where<Content>(rg => rg.ReleaseDate >= startDate && rg.ReleaseDate <= endDate)
                .Join<Content, Game>((l, r) => l.GameId == r.Id);

            if (!includeSpecials)
            {
                builder = builder.Where<Content>(e => e.PlatformId != 0);
            }

            if (!includeUnmonitored)
            {
                builder = builder.Where<Content>(e => e.Monitored == true)
                    .Where<Game>(e => e.Monitored == true);
            }

            return Query(builder);
        }

        public void SetMonitoredFlat(Content content, bool monitored)
        {
            content.Monitored = monitored;
            SetFields(content, p => p.Monitored);

            ModelUpdated(content, true);
        }

        public void SetMonitoredByPort(int gameId, int platformId, bool monitored)
        {
            using (var conn = _database.OpenConnection())
            {
                conn.Execute("UPDATE \"Contents\" SET \"Monitored\" = @monitored WHERE \"GameId\" = @gameId AND \"PlatformId\" = @platformId AND \"Monitored\" != @monitored",
                    new { gameId = gameId, platformId = platformId, monitored = monitored });
            }
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var contents = ids.Select(x => new Content { Id = x, Monitored = monitored }).ToList();
            SetFields(contents, p => p.Monitored);
        }

        public List<int> SetMonitored(int gameId, MonitorTypes monitor, int firstSeason, int lastSeason)
        {
            var parameters = new DynamicParameters();
            parameters.Add("gameId", gameId);

            using var conn = _database.OpenConnection();

            if (monitor is MonitorTypes.MonitorSpecials or MonitorTypes.UnmonitorSpecials)
            {
                SetMonitoredWhere(conn, null, "\"GameId\" = @gameId AND \"PlatformId\" = 0", monitor == MonitorTypes.MonitorSpecials, parameters);

                return GetPlatformIdsWithMonitoredContents(conn, gameId);
            }

            if (monitor == MonitorTypes.None)
            {
                SetMonitoredWhere(conn, null, "\"GameId\" = @gameId", false, parameters);

                return new List<int>();
            }

            string predicate;

            if (monitor == MonitorTypes.All)
            {
                predicate = "\"PlatformId\" > 0";
            }
            else if (monitor == MonitorTypes.Future)
            {
                predicate = "\"PlatformId\" > 0 AND (\"ReleaseDate\" IS NULL OR \"ReleaseDate\" >= @now)";
                parameters.Add("now", DateTime.UtcNow);
            }
            else if (monitor == MonitorTypes.Missing)
            {
                predicate = "\"PlatformId\" > 0 AND \"EpisodeFileId\" = 0";
            }
            else if (monitor == MonitorTypes.Existing)
            {
                predicate = "\"PlatformId\" > 0 AND \"EpisodeFileId\" <> 0";
            }
            else if (monitor == MonitorTypes.Pilot)
            {
                predicate = "\"PlatformId\" > 0 AND \"PlatformId\" = @firstSeason AND \"ContentNumber\" = 1";
                parameters.Add("firstSeason", firstSeason);
            }
            else if (monitor == MonitorTypes.FirstSeason)
            {
                predicate = "\"PlatformId\" > 0 AND \"PlatformId\" = @firstSeason";
                parameters.Add("firstSeason", firstSeason);
            }
#pragma warning disable CS0612
            else if (monitor is MonitorTypes.LastSeason or MonitorTypes.LatestSeason)
#pragma warning restore CS0612
            {
                predicate = "\"PlatformId\" > 0 AND \"PlatformId\" = @lastSeason";
                parameters.Add("lastSeason", lastSeason);
            }
            else if (monitor == MonitorTypes.Recent)
            {
                predicate = "\"PlatformId\" > 0 AND (\"ReleaseDate\" IS NULL OR \"ReleaseDate\" >= @cutoff)";
                parameters.Add("cutoff", DateTime.UtcNow.AddDays(-90));
            }
            else
            {
                return GetPlatformIdsWithMonitoredContents(conn, gameId);
            }

            using (var tran = conn.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                SetMonitoredWhere(conn, tran, $"\"GameId\" = @gameId AND ({predicate})", true, parameters);
                SetMonitoredWhere(conn, tran, $"\"GameId\" = @gameId AND NOT ({predicate})", false, parameters);
                tran.Commit();
            }

            return GetPlatformIdsWithMonitoredContents(conn, gameId);
        }

        public void SetFileId(Content content, int fileId)
        {
            content.EpisodeFileId = fileId;

            SetFields(content, ep => ep.EpisodeFileId);

            ModelUpdated(content, true);
        }

        public void ClearFileId(Content content, bool unmonitor)
        {
            content.EpisodeFileId = 0;
            content.Monitored &= !unmonitor;

            SetFields(content, ep => ep.EpisodeFileId, ep => ep.Monitored);

            ModelUpdated(content, true);
        }

        private SqlBuilder ContentsWithoutFilesBuilder(DateTime currentTime, int startingPlatformId, HashSet<int> gameTags)
        {
            var builder = Builder()
                .Join<Content, Game>((l, r) => l.GameId == r.Id)
                .Where<Content>(f => f.EpisodeFileId == 0)
                .Where<Content>(f => f.PlatformId >= startingPlatformId)
                .Where(BuildAirDateUtcCutoffWhereClause(currentTime));

            if (gameTags is { Count: > 0 })
            {
                builder = builder.Where(BuildGameTagsWhereClause(gameTags));
            }

            return builder;
        }

        private string BuildAirDateUtcCutoffWhereClause(DateTime currentTime)
        {
            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                return string.Format("\"Contents\".\"ReleaseDate\" + make_interval(mins => \"Games\".\"Runtime\") <= '{0}'",
                                     currentTime.ToString("yyyy-MM-dd HH:mm:ss"));
            }

            return string.Format("datetime(strftime('%s', \"Contents\".\"ReleaseDate\") + \"Games\".\"Runtime\" * 60,  'unixepoch') <= '{0}'",
                                 currentTime.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        private SqlBuilder ContentsWhereCutoffUnmetBuilder(List<QualitiesBelowCutoff> qualitiesBelowCutoff, int startingPlatformId, HashSet<int> gameTags, List<int> qualities, bool joinQualityRanks)
        {
            var builder = Builder()
                .Join<Content, Game>((e, s) => e.GameId == s.Id)
                .LeftJoin<Content, EpisodeFile>((e, ef) => e.EpisodeFileId == ef.Id)
                .Where<Content>(e => e.EpisodeFileId != 0)
                .Where<Content>(e => e.PlatformId >= startingPlatformId)
                .Where(
                    string.Format("({0})",
                        BuildQualityCutoffWhereClause(qualitiesBelowCutoff)));

            if (gameTags is { Count: > 0 })
            {
                builder = builder.Where(BuildGameTagsWhereClause(gameTags));
            }

            if (qualities is { Count: > 0 })
            {
                builder = builder.Where(BuildQualityFilterWhereClause(qualities));
            }

            builder = builder
                .GroupBy<Content>(e => e.Id)
                .GroupBy<Game>(s => s.Id);

            if (joinQualityRanks)
            {
                var qualityIdExpr = _database.DatabaseType == DatabaseType.PostgreSQL
                    ? "(\"EpisodeFiles\".\"Quality\"::jsonb ->> 'quality')::int"
                    : "json_extract(\"EpisodeFiles\".\"Quality\", '$.quality')";

                builder.LeftJoin(
                    $"\"QualityProfileQualityRanks\" AS \"r\" " +
                    $"ON \"r\".\"ProfileId\" = \"Games\".\"QualityProfileId\" " +
                    $"AND \"r\".\"QualityId\" = {qualityIdExpr}");
            }

            return builder;
        }

        private string BuildQualityCutoffWhereClause(List<QualitiesBelowCutoff> qualitiesBelowCutoff)
        {
            var clauses = new List<string>();

            foreach (var profile in qualitiesBelowCutoff)
            {
                foreach (var belowCutoff in profile.QualityIds)
                {
                    clauses.Add(string.Format("(\"Games\".\"QualityProfileId\" = {0} AND \"EpisodeFiles\".\"Quality\" LIKE '%_quality_: {1},%')", profile.ProfileId, belowCutoff));
                }
            }

            return string.Format("({0})", string.Join(" OR ", clauses));
        }

        private string BuildGameTagsWhereClause(HashSet<int> tagIds)
        {
            var ids = string.Join(",", tagIds);

            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                return string.Format(
                    "EXISTS (SELECT 1 FROM jsonb_array_elements_text(\"Games\".\"Tags\"::jsonb) AS elem WHERE elem::int IN ({0}))",
                    ids);
            }

            return string.Format(
                "EXISTS (SELECT 1 FROM json_each(\"Games\".\"Tags\") WHERE json_each.value IN ({0}))",
                ids);
        }

        private string BuildQualityFilterWhereClause(List<int> qualityIds)
        {
            var clauses = qualityIds
                .Select(id => string.Format("\"EpisodeFiles\".\"Quality\" LIKE '%_quality_: {0},%'", id))
                .ToList();

            return string.Format("({0})", string.Join(" OR ", clauses));
        }

        private List<int> GetPlatformIdsWithMonitoredContents(IDbConnection conn, int gameId)
        {
            return conn.Query<int>("SELECT DISTINCT \"PlatformId\" FROM \"Contents\" WHERE \"GameId\" = @gameId AND \"Monitored\" = @monitored",
                new { gameId, monitored = true }).ToList();
        }

        private void SetMonitoredWhere(IDbConnection conn, IDbTransaction tran, string whereClause, bool monitored, DynamicParameters parameters)
        {
            var p = new DynamicParameters(parameters);
            p.Add("monitored", monitored);

            conn.Execute($"UPDATE \"Contents\" SET \"Monitored\" = @monitored WHERE {whereClause} AND \"Monitored\" <> @monitored", p, tran);
        }

        private Content FindOneByAirDate(int gameId, string date)
        {
            var contents = Query(s => s.GameId == gameId && s.AirDate == date).ToList();

            if (!contents.Any())
            {
                return null;
            }

            if (contents.Count == 1)
            {
                return contents.First();
            }

            _logger.Debug("Multiple episodes with the same air date were found, will exclude specials");

            var regularContents = contents.Where(e => e.PlatformId > 0).ToList();

            if (regularContents.Count == 1)
            {
                _logger.Debug("Left with one episode after excluding specials");
                return regularContents.First();
            }

            throw new InvalidOperationException("Multiple episodes with the same air date found");
        }
    }
}
