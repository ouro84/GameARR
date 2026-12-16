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
        Content Find(int seriesId, int season, int episodeNumber);
        Content Find(int seriesId, int absoluteEpisodeNumber);
        List<Content> Find(int seriesId, string date);
        List<Content> GetContents(int seriesId);
        List<Content> GetContents(int seriesId, int seasonNumber);
        List<Content> GetContentsByGameIds(List<int> seriesIds);
        List<Content> GetContentByFileId(int fileId);
        List<Content> ContentsWithFiles(int seriesId);
        PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null);
        PagingSpec<Content> ContentsWhereCutoffUnmet(PagingSpec<Content> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> seriesTags = null, List<int> quality = null);
        List<Content> ContentsBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials);
        void SetMonitoredFlat(Content episode, bool monitored);
        void SetMonitoredByPort(int seriesId, int seasonNumber, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        List<int> SetMonitored(int seriesId, MonitorTypes monitor, int firstSeason, int lastSeason);
        void SetFileId(Content episode, int fileId);
        void ClearFileId(Content episode, bool unmonitor);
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
            _database.QueryJoined<Content, Game>(builder, (episode, series) =>
            {
                episode.Game = series;
                return episode;
            });

        public Content Find(int seriesId, int season, int episodeNumber)
        {
            return Query(s => s.GameId == seriesId && s.PlatformId == season && s.ContentNumber == episodeNumber)
                               .SingleOrDefault();
        }

        public Content Find(int seriesId, int absoluteEpisodeNumber)
        {
            return Query(s => s.GameId == seriesId && s.AbsoluteEpisodeNumber == absoluteEpisodeNumber)
                        .SingleOrDefault();
        }

        public List<Content> Find(int seriesId, string date)
        {
            return Query(s => s.GameId == seriesId && s.AirDate == date).ToList();
        }

        public List<Content> GetContents(int seriesId)
        {
            return Query(s => s.GameId == seriesId).ToList();
        }

        public List<Content> GetContents(int seriesId, int seasonNumber)
        {
            return Query(s => s.GameId == seriesId && s.PlatformId == seasonNumber).ToList();
        }

        public List<Content> GetContentsByGameIds(List<int> seriesIds)
        {
            return Query(s => seriesIds.Contains(s.GameId)).ToList();
        }

        public List<Content> GetContentByFileId(int fileId)
        {
            return Query(e => e.EpisodeFileId == fileId).ToList();
        }

        public List<Content> ContentsWithFiles(int seriesId)
        {
            var builder = Builder()
                .Join<Content, EpisodeFile>((e, ef) => e.EpisodeFileId == ef.Id)
                .Where<Content>(e => e.GameId == seriesId);

            return _database.QueryJoined<Content, EpisodeFile>(
                builder,
                (episode, episodeFile) =>
                {
                    episode.EpisodeFile = episodeFile;
                    return episode;
                }).ToList();
        }

        public PagingSpec<Content> ContentsWithoutFiles(PagingSpec<Content> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null)
        {
            var currentTime = DateTime.UtcNow;
            var startingSeasonNumber = 1;

            if (includeSpecials)
            {
                startingSeasonNumber = 0;
            }

            pagingSpec.Records = GetPagedRecords(ContentsWithoutFilesBuilder(currentTime, startingSeasonNumber, seriesTags), pagingSpec, PagedQuery);
            pagingSpec.TotalRecords = GetPagedRecordCount(ContentsWithoutFilesBuilder(currentTime, startingSeasonNumber, seriesTags).SelectCountDistinct<Content>(x => x.Id), pagingSpec);

            return pagingSpec;
        }

        public PagingSpec<Content> ContentsWhereCutoffUnmet(PagingSpec<Content> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> seriesTags = null, List<int> quality = null)
        {
            var startingSeasonNumber = includeSpecials ? 0 : 1;
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "MAX(COALESCE(\"r\".\"Score\", -1))" : null;

            pagingSpec.Records = GetPagedRecords(ContentsWhereCutoffUnmetBuilder(qualitiesBelowCutoff, startingSeasonNumber, seriesTags, quality, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(Content))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(ContentsWhereCutoffUnmetBuilder(qualitiesBelowCutoff, startingSeasonNumber, seriesTags, quality, sortingByQuality).Select(typeof(Content)), pagingSpec, countTemplate);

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

        public void SetMonitoredFlat(Content episode, bool monitored)
        {
            episode.Monitored = monitored;
            SetFields(episode, p => p.Monitored);

            ModelUpdated(episode, true);
        }

        public void SetMonitoredByPort(int seriesId, int seasonNumber, bool monitored)
        {
            using (var conn = _database.OpenConnection())
            {
                conn.Execute("UPDATE \"Contents\" SET \"Monitored\" = @monitored WHERE \"GameId\" = @seriesId AND \"PlatformId\" = @seasonNumber AND \"Monitored\" != @monitored",
                    new { seriesId = seriesId, seasonNumber = seasonNumber, monitored = monitored });
            }
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var episodes = ids.Select(x => new Content { Id = x, Monitored = monitored }).ToList();
            SetFields(episodes, p => p.Monitored);
        }

        public List<int> SetMonitored(int seriesId, MonitorTypes monitor, int firstSeason, int lastSeason)
        {
            var parameters = new DynamicParameters();
            parameters.Add("seriesId", seriesId);

            using var conn = _database.OpenConnection();

            if (monitor is MonitorTypes.MonitorSpecials or MonitorTypes.UnmonitorSpecials)
            {
                SetMonitoredWhere(conn, null, "\"GameId\" = @seriesId AND \"PlatformId\" = 0", monitor == MonitorTypes.MonitorSpecials, parameters);

                return GetPlatformIdsWithMonitoredContents(conn, seriesId);
            }

            if (monitor == MonitorTypes.None)
            {
                SetMonitoredWhere(conn, null, "\"GameId\" = @seriesId", false, parameters);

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
                return GetPlatformIdsWithMonitoredContents(conn, seriesId);
            }

            using (var tran = conn.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                SetMonitoredWhere(conn, tran, $"\"GameId\" = @seriesId AND ({predicate})", true, parameters);
                SetMonitoredWhere(conn, tran, $"\"GameId\" = @seriesId AND NOT ({predicate})", false, parameters);
                tran.Commit();
            }

            return GetPlatformIdsWithMonitoredContents(conn, seriesId);
        }

        public void SetFileId(Content episode, int fileId)
        {
            episode.EpisodeFileId = fileId;

            SetFields(episode, ep => ep.EpisodeFileId);

            ModelUpdated(episode, true);
        }

        public void ClearFileId(Content episode, bool unmonitor)
        {
            episode.EpisodeFileId = 0;
            episode.Monitored &= !unmonitor;

            SetFields(episode, ep => ep.EpisodeFileId, ep => ep.Monitored);

            ModelUpdated(episode, true);
        }

        private SqlBuilder ContentsWithoutFilesBuilder(DateTime currentTime, int startingSeasonNumber, HashSet<int> seriesTags)
        {
            var builder = Builder()
                .Join<Content, Game>((l, r) => l.GameId == r.Id)
                .Where<Content>(f => f.EpisodeFileId == 0)
                .Where<Content>(f => f.PlatformId >= startingSeasonNumber)
                .Where(BuildAirDateUtcCutoffWhereClause(currentTime));

            if (seriesTags is { Count: > 0 })
            {
                builder = builder.Where(BuildGameTagsWhereClause(seriesTags));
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

        private SqlBuilder ContentsWhereCutoffUnmetBuilder(List<QualitiesBelowCutoff> qualitiesBelowCutoff, int startingSeasonNumber, HashSet<int> seriesTags, List<int> qualities, bool joinQualityRanks)
        {
            var builder = Builder()
                .Join<Content, Game>((e, s) => e.GameId == s.Id)
                .LeftJoin<Content, EpisodeFile>((e, ef) => e.EpisodeFileId == ef.Id)
                .Where<Content>(e => e.EpisodeFileId != 0)
                .Where<Content>(e => e.PlatformId >= startingSeasonNumber)
                .Where(
                    string.Format("({0})",
                        BuildQualityCutoffWhereClause(qualitiesBelowCutoff)));

            if (seriesTags is { Count: > 0 })
            {
                builder = builder.Where(BuildGameTagsWhereClause(seriesTags));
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

        private List<int> GetPlatformIdsWithMonitoredContents(IDbConnection conn, int seriesId)
        {
            return conn.Query<int>("SELECT DISTINCT \"PlatformId\" FROM \"Contents\" WHERE \"GameId\" = @seriesId AND \"Monitored\" = @monitored",
                new { seriesId, monitored = true }).ToList();
        }

        private void SetMonitoredWhere(IDbConnection conn, IDbTransaction tran, string whereClause, bool monitored, DynamicParameters parameters)
        {
            var p = new DynamicParameters(parameters);
            p.Add("monitored", monitored);

            conn.Execute($"UPDATE \"Contents\" SET \"Monitored\" = @monitored WHERE {whereClause} AND \"Monitored\" <> @monitored", p, tran);
        }

        private Content FindOneByAirDate(int seriesId, string date)
        {
            var episodes = Query(s => s.GameId == seriesId && s.AirDate == date).ToList();

            if (!episodes.Any())
            {
                return null;
            }

            if (episodes.Count == 1)
            {
                return episodes.First();
            }

            _logger.Debug("Multiple episodes with the same air date were found, will exclude specials");

            var regularEpisodes = episodes.Where(e => e.PlatformId > 0).ToList();

            if (regularEpisodes.Count == 1)
            {
                _logger.Debug("Left with one episode after excluding specials");
                return regularEpisodes.First();
            }

            throw new InvalidOperationException("Multiple episodes with the same air date found");
        }
    }
}
