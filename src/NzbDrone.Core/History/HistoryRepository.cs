using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.History
{
    public interface IHistoryRepository : IBasicRepository<ContentHistory>
    {
        ContentHistory MostRecentForContent(int contentId);
        List<ContentHistory> FindByContentId(int contentId);
        ContentHistory MostRecentForDownloadId(string downloadId);
        List<ContentHistory> FindByDownloadId(string downloadId);
        List<ContentHistory> GetByGame(int gameId, ContentHistoryEventType? eventType);
        List<ContentHistory> GetByPort(int gameId, int platformId, ContentHistoryEventType? eventType);
        List<ContentHistory> GetByContent(int contentId, ContentHistoryEventType? eventType);
        List<ContentHistory> FindDownloadHistory(int gameId, QualityModel quality);
        void DeleteForGames(List<int> gameIds);
        List<ContentHistory> Since(DateTime date, ContentHistoryEventType? eventType);
        PagingSpec<ContentHistory> GetPaged(PagingSpec<ContentHistory> pagingSpec, int[] languages, int[] qualities);
    }

    public class HistoryRepository : BasicRepository<ContentHistory>, IHistoryRepository
    {
        public HistoryRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public ContentHistory MostRecentForContent(int contentId)
        {
            return Query(h => h.ContentId == contentId).MaxBy(h => h.Date);
        }

        public List<ContentHistory> FindByContentId(int contentId)
        {
            return Query(h => h.ContentId == contentId)
                        .OrderByDescending(h => h.Date)
                        .ToList();
        }

        public ContentHistory MostRecentForDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId).MaxBy(h => h.Date);
        }

        public List<ContentHistory> FindByDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId);
        }

        public List<ContentHistory> GetByGame(int gameId, ContentHistoryEventType? eventType)
        {
            var builder = Builder().Join<ContentHistory, Game>((h, a) => h.GameId == a.Id)
                                   .Join<ContentHistory, Content>((h, a) => h.ContentId == a.Id)
                                   .Where<ContentHistory>(h => h.GameId == gameId);

            if (eventType.HasValue)
            {
                builder.Where<ContentHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<ContentHistory, Content>(
                builder,
                (history, content) =>
                {
                    history.Content = content;
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<ContentHistory> GetByPort(int gameId, int platformId, ContentHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<ContentHistory, Content>((h, a) => h.ContentId == a.Id)
                .Join<ContentHistory, Game>((h, a) => h.GameId == a.Id)
                .Where<ContentHistory>(h => h.GameId == gameId && h.Content.PlatformId == platformId);

            if (eventType.HasValue)
            {
                builder.Where<ContentHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<ContentHistory, Content>(
                builder,
                (history, content) =>
                {
                    history.Content = content;
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<ContentHistory> GetByContent(int contentId, ContentHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<ContentHistory, Game>((h, a) => h.GameId == a.Id)
                .Join<ContentHistory, Content>((h, a) => h.ContentId == a.Id)
                .Where<ContentHistory>(h => h.ContentId == contentId);

            if (eventType.HasValue)
            {
                builder.Where<ContentHistory>(h => h.EventType == eventType);
            }

            return Query(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<ContentHistory> FindDownloadHistory(int gameId, QualityModel quality)
        {
            return Query(h =>
                 h.GameId == gameId &&
                 h.Quality == quality &&
                 (h.EventType == ContentHistoryEventType.Grabbed ||
                 h.EventType == ContentHistoryEventType.DownloadFailed ||
                 h.EventType == ContentHistoryEventType.DownloadFolderImported))
                 .ToList();
        }

        public void DeleteForGames(List<int> gameIds)
        {
            Delete(c => gameIds.Contains(c.GameId));
        }

        public List<ContentHistory> Since(DateTime date, ContentHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<ContentHistory, Game>((h, a) => h.GameId == a.Id)
                .Join<ContentHistory, Content>((h, a) => h.ContentId == a.Id)
                .Where<ContentHistory>(x => x.Date >= date);

            if (eventType.HasValue)
            {
                builder.Where<ContentHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<ContentHistory, Game, Content>(builder, (history, game, content) =>
            {
                history.Game = game;
                history.Content = content;
                return history;
            }).OrderBy(h => h.Date).ToList();
        }

        public PagingSpec<ContentHistory> GetPaged(PagingSpec<ContentHistory> pagingSpec, int[] languages, int[] qualities)
        {
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "COALESCE(\"r\".\"Score\", -1)" : null;

            pagingSpec.Records = GetPagedRecords(PagedBuilder(languages, qualities, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(ContentHistory))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(PagedBuilder(languages, qualities, sortingByQuality).Select(typeof(ContentHistory)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        private SqlBuilder PagedBuilder(int[] languages, int[] qualities, bool joinQualityRanks)
        {
            var builder = Builder()
                .Join<ContentHistory, Game>((h, a) => h.GameId == a.Id)
                .Join<ContentHistory, Content>((h, a) => h.ContentId == a.Id);

            if (joinQualityRanks)
            {
                builder.LeftJoin(
                    $"\"QualityProfileQualityRanks\" AS \"r\" " +
                    $"ON \"r\".\"ProfileId\" = \"Games\".\"QualityProfileId\" " +
                    $"AND \"r\".\"QualityId\" = json_extract(\"History\".\"Quality\", '$.quality')");
            }

            if (languages is { Length: > 0 })
            {
                builder.Where($"({BuildLanguageWhereClause(languages)})");
            }

            if (qualities is { Length: > 0 })
            {
                builder.Where($"({BuildQualityWhereClause(qualities)})");
            }

            return builder;
        }

        protected override IEnumerable<ContentHistory> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<ContentHistory, Game, Content>(builder, (history, game, content) =>
            {
                history.Game = game;
                history.Content = content;
                return history;
            });

        private string BuildLanguageWhereClause(int[] languages)
        {
            var clauses = new List<string>();

            foreach (var language in languages)
            {
                // There are 4 different types of values we should see:
                // - Not the last value in the array
                // - When it's the last value in the array and on different OSes
                // - When it was converted from a single language

                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ContentHistory))}\".\"Languages\" LIKE '[% {language},%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ContentHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(13) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ContentHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(10) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ContentHistory))}\".\"Languages\" LIKE '[{language}]'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }

        private string BuildQualityWhereClause(int[] qualities)
        {
            var clauses = new List<string>();

            foreach (var quality in qualities)
            {
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ContentHistory))}\".\"Quality\" LIKE '%_quality_: {quality},%'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }
    }
}
