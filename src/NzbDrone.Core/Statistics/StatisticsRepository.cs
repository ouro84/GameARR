using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Statistics;

public interface IStatisticsRepository
{
    LibraryStatistics GetLibraryStatistics(StatisticsFilter filter = null);
}

public class StatisticsRepository : IStatisticsRepository
{
    private const string _selectGamesTemplate = "SELECT /**select**/ FROM \"Games\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectContentsTemplate = "SELECT /**select**/ FROM \"Contents\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectContentFilesTemplate = "SELECT /**select**/ FROM \"ContentFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectQualityProfilesTemplate = "SELECT /**select**/ FROM \"QualityProfiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectTagsTemplate = "SELECT /**select**/ FROM \"Tags\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

    private readonly IMainDatabase _database;

    public StatisticsRepository(IMainDatabase database)
    {
        _database = database;
    }

    public LibraryStatistics GetLibraryStatistics(StatisticsFilter filter = null)
    {
        var currentDate = DateTime.UtcNow;
        var gameFilter = BuildGameFilter(filter);

        var gameCounts = QuerySingle<GameCounts>(GamesBuilder(gameFilter), _selectGamesTemplate);
        var completedGameCounts = QueryGrouped<CompletedGameCounts>(
            CompletedGamesBuilder(currentDate, gameFilter),
            _selectContentsTemplate,
            @"COALESCE(SUM(CASE WHEN ""ContentCount"" > 0 AND ""ContentCount"" = ""ContentFileCount"" THEN 1 ELSE 0 END), 0) AS CompletedGameCount");
        var portCounts = QueryGrouped<PortCounts>(
            PortsBuilder(currentDate, gameFilter),
            _selectContentsTemplate,
            @"COUNT(*) AS PortCount, COALESCE(SUM(CASE WHEN ""ContentCount"" > 0 AND ""ContentCount"" = ""ContentFileCount"" THEN 1 ELSE 0 END), 0) AS CompletedPortCount");
        var contentCounts = QuerySingle<ContentCounts>(ContentsBuilder(currentDate, gameFilter), _selectContentsTemplate);
        var contentFileCounts = QuerySingle<ContentFileCounts>(ContentFilesBuilder(gameFilter), _selectContentFilesTemplate);
        var qualityProfileCounts = Query<QualityProfileCounts>(QualityProfilesBuilder(gameFilter), _selectQualityProfilesTemplate);
        var qualityProfileFileCounts = Query<QualityProfileFileCounts>(ContentFilesPerProfileBuilder(gameFilter), _selectContentFilesTemplate);
        var qualityCounts = Query<QualityCounts>(ContentFilesPerQualityBuilder(gameFilter), _selectContentFilesTemplate);
        var tagCounts = Query<TagCounts>(TagsBuilder(gameFilter), _selectTagsTemplate);
        var tagFileCounts = Query<TagFileCounts>(ContentFilesPerTagBuilder(gameFilter), _selectContentFilesTemplate);

        return new LibraryStatistics
        {
            GameCount = gameCounts.GameCount,
            MonitoredGameCount = gameCounts.MonitoredGameCount,
            CompletedGameCount = completedGameCounts.CompletedGameCount,
            ReleasedGameCount = gameCounts.ReleasedGameCount,
            CancelledGameCount = gameCounts.CancelledGameCount,
            UpcomingGameCount = gameCounts.UpcomingGameCount,
            DeletedGameCount = gameCounts.DeletedGameCount,
            PortCount = portCounts.PortCount,
            CompletedPortCount = portCounts.CompletedPortCount,
            TotalContentCount = contentCounts.TotalContentCount,
            MonitoredContentCount = contentCounts.MonitoredContentCount,
            DownloadedContentCount = contentCounts.DownloadedContentCount,
            MissingContentCount = contentCounts.MissingContentCount,
            UnreleasedContentCount = contentCounts.UnreleasedContentCount,
            ContentFileCount = contentFileCounts.ContentFileCount,
            SizeOnDisk = contentFileCounts.SizeOnDisk,
            QualityProfileStatistics = MapQualityProfileStatistics(qualityProfileCounts, qualityProfileFileCounts),
            QualityStatistics = MapQualityStatistics(qualityCounts),
            TagStatistics = MapTagStatistics(tagCounts, tagFileCounts)
        };
    }

    private GameFilter BuildGameFilter(StatisticsFilter filter)
    {
        if (filter == null)
        {
            return null;
        }

        var conditions = new List<string>();
        var parameters = new DynamicParameters();

        if (filter.RootFolderPaths?.Count > 0)
        {
            var pathConditions = new List<string>();

            for (var i = 0; i < filter.RootFolderPaths.Count; i++)
            {
                // Ensure a trailing separator so '/tv' doesn't match game under '/tv2'
                var path = filter.RootFolderPaths[i];
                var separator = path.Contains('\\') ? '\\' : '/';
                var pathPrefix = path.TrimEnd('/', '\\') + separator;

                // SUBSTR instead of LIKE so characters in the path aren't treated as wildcards
                pathConditions.Add($@"SUBSTR(""Games"".""Path"", 1, @pathPrefixLength{i}) = @pathPrefix{i}");
                parameters.Add($"pathPrefix{i}", pathPrefix, null);
                parameters.Add($"pathPrefixLength{i}", pathPrefix.Length, null);
            }

            conditions.Add(BuildConditionGroup(pathConditions, filter.RootFolderPathsNot));
        }

        if (filter.TagIds?.Count > 0)
        {
            var tagConditions = new List<string>();

            for (var i = 0; i < filter.TagIds.Count; i++)
            {
                tagConditions.Add(GameHasTagExpression($"@tagIdFilter{i}"));
                parameters.Add($"tagIdFilter{i}", filter.TagIds[i], null);
            }

            conditions.Add(BuildConditionGroup(tagConditions, filter.TagIdsNot));
        }

        if (filter.QualityProfileIds?.Count > 0)
        {
            var profileConditions = new List<string>();

            for (var i = 0; i < filter.QualityProfileIds.Count; i++)
            {
                profileConditions.Add($@"""Games"".""QualityProfileId"" = @qualityProfileIdFilter{i}");
                parameters.Add($"qualityProfileIdFilter{i}", filter.QualityProfileIds[i], null);
            }

            conditions.Add(BuildConditionGroup(profileConditions, filter.QualityProfileIdsNot));
        }

        if (filter.Monitored.HasValue)
        {
            conditions.Add(@"""Games"".""Monitored"" = @monitoredFilter");
            parameters.Add("monitoredFilter", filter.Monitored.Value, null);
        }

        if (conditions.Count == 0)
        {
            return null;
        }

        return new GameFilter
        {
            Condition = string.Join(" AND ", conditions),
            Parameters = parameters
        };
    }

    private static string BuildConditionGroup(List<string> conditions, bool negate)
    {
        var group = $"({string.Join(" OR ", conditions)})";

        return negate ? $"NOT {group}" : group;
    }

    private static List<QualityProfileStatistics> MapQualityProfileStatistics(List<QualityProfileCounts> profileCounts, List<QualityProfileFileCounts> fileCounts)
    {
        var fileCountsByProfile = fileCounts.ToDictionary(f => f.QualityProfileId);

        return profileCounts.Select(p =>
        {
            var files = fileCountsByProfile.GetValueOrDefault(p.QualityProfileId);

            return new QualityProfileStatistics
            {
                QualityProfileId = p.QualityProfileId,
                Name = p.Name,
                GameCount = p.GameCount,
                ContentFileCount = files?.ContentFileCount ?? 0,
                SizeOnDisk = files?.SizeOnDisk ?? 0
            };
        }).ToList();
    }

    private static List<TagStatistics> MapTagStatistics(List<TagCounts> tagCounts, List<TagFileCounts> fileCounts)
    {
        var fileCountsByTag = fileCounts.ToDictionary(f => f.TagId);

        return tagCounts.Select(t =>
        {
            var files = fileCountsByTag.GetValueOrDefault(t.TagId);

            return new TagStatistics
            {
                TagId = t.TagId,
                Label = t.Label,
                GameCount = t.GameCount,
                ContentFileCount = files?.ContentFileCount ?? 0,
                SizeOnDisk = files?.SizeOnDisk ?? 0
            };
        }).ToList();
    }

    private static List<QualityStatistics> MapQualityStatistics(List<QualityCounts> qualityCounts)
    {
        return qualityCounts.OrderBy(q => q.QualityId)
                            .Select(q => new QualityStatistics
                            {
                                Quality = Quality.FindById(q.QualityId),
                                ContentFileCount = q.ContentFileCount,
                                SizeOnDisk = q.SizeOnDisk
                            })
                            .ToList();
    }

    private T QuerySingle<T>(SqlBuilder builder, string template)
    {
        return Query<T>(builder, template).Single();
    }

    private List<T> Query<T>(SqlBuilder builder, string template)
    {
        var sql = builder.AddTemplate(template).LogQuery();

        using var conn = _database.OpenConnection();

        return conn.Query<T>(sql.RawSql, sql.Parameters).ToList();
    }

    private T QueryGrouped<T>(SqlBuilder builder, string template, string outerSelect)
    {
        var sql = builder.AddTemplate(template).LogQuery();
        var wrappedSql = $"SELECT {outerSelect} FROM ({sql.RawSql}) AS \"Grouped\"";

        using var conn = _database.OpenConnection();

        return conn.Query<T>(wrappedSql, sql.Parameters).Single();
    }

    // Per-group sums matching the game statistics ContentCount semantics
    private SqlBuilder ContentProgressBuilder(DateTime currentDate)
    {
        var parameters = new DynamicParameters();
        parameters.Add("currentDate", currentDate, null);

        return new SqlBuilder()
            .Select(@"SUM(CASE WHEN (""Contents"".""Monitored"" = 1 AND ""Contents"".""ReleaseDate"" <= @currentDate) OR ""Contents"".""ContentFileId"" > 0 THEN 1 ELSE 0 END) AS ""ContentCount"",
                         SUM(CASE WHEN ""Contents"".""ContentFileId"" > 0 THEN 1 ELSE 0 END) AS ""ContentFileCount""",
                parameters);
    }

    private SqlBuilder CompletedGamesBuilder(DateTime currentDate, GameFilter gameFilter)
    {
        var builder = ContentProgressBuilder(currentDate)
            .GroupBy(@"""Contents"".""GameId""");

        if (gameFilter != null)
        {
            builder.Join<Content, Game>((e, s) => e.GameId == s.Id)
                   .Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder PortsBuilder(DateTime currentDate, GameFilter gameFilter)
    {
        var builder = ContentProgressBuilder(currentDate)
            .GroupBy(@"""Contents"".""GameId"", ""Contents"".""PlatformId""");

        if (gameFilter != null)
        {
            builder.Join<Content, Game>((e, s) => e.GameId == s.Id)
                   .Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder GamesBuilder(GameFilter gameFilter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("released", (int)GameStatusType.Released, null);
        parameters.Add("cancelled", (int)GameStatusType.Cancelled, null);
        parameters.Add("upcoming", (int)GameStatusType.Upcoming, null);
        parameters.Add("deleted", (int)GameStatusType.Deleted, null);

        var builder = new SqlBuilder()
            .Select(@"COUNT(*) AS GameCount,
                         COALESCE(SUM(CASE WHEN ""Monitored"" = 1 THEN 1 ELSE 0 END), 0) AS MonitoredGameCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @released THEN 1 ELSE 0 END), 0) AS ReleasedGameCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @cancelled THEN 1 ELSE 0 END), 0) AS CancelledGameCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @upcoming THEN 1 ELSE 0 END), 0) AS UpcomingGameCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @deleted THEN 1 ELSE 0 END), 0) AS DeletedGameCount",
                parameters);

        if (gameFilter != null)
        {
            builder.Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder ContentsBuilder(DateTime currentDate, GameFilter gameFilter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("currentDate", currentDate, null);

        var builder = new SqlBuilder()
            .Select(@"COUNT(*) AS TotalContentCount,
                         COALESCE(SUM(CASE WHEN ""Contents"".""Monitored"" = 1 THEN 1 ELSE 0 END), 0) AS MonitoredContentCount,
                         COALESCE(SUM(CASE WHEN ""Contents"".""ContentFileId"" > 0 THEN 1 ELSE 0 END), 0) AS DownloadedContentCount,
                         COALESCE(SUM(CASE WHEN ""Contents"".""ContentFileId"" = 0 AND ""Contents"".""Monitored"" = 1 AND ""Games"".""Monitored"" = 1 AND ""Contents"".""ReleaseDate"" <= @currentDate THEN 1 ELSE 0 END), 0) AS MissingContentCount,
                         COALESCE(SUM(CASE WHEN ""Contents"".""ContentFileId"" = 0 AND (""Contents"".""ReleaseDate"" IS NULL OR ""Contents"".""ReleaseDate"" > @currentDate) THEN 1 ELSE 0 END), 0) AS UnreleasedContentCount",
                parameters)
            .Join<Content, Game>((e, s) => e.GameId == s.Id);

        if (gameFilter != null)
        {
            builder.Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder ContentFilesBuilder(GameFilter gameFilter)
    {
        var builder = new SqlBuilder()
            .Select(@"COUNT(*) AS ContentFileCount,
                        COALESCE(SUM(COALESCE(""ContentFiles"".""Size"", 0)), 0) AS SizeOnDisk");

        if (gameFilter != null)
        {
            builder.Join<ContentFile, Game>((f, s) => f.GameId == s.Id)
                   .Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder QualityProfilesBuilder(GameFilter gameFilter)
    {
        // Filtering in the join keeps profiles without matching game in the results
        var gameJoin = @"""Games"" ON ""Games"".""QualityProfileId"" = ""QualityProfiles"".""Id""";

        if (gameFilter != null)
        {
            gameJoin += $" AND {gameFilter.Condition}";
        }

        return new SqlBuilder()
            .Select(@"""QualityProfiles"".""Id"" AS QualityProfileId,
                        ""QualityProfiles"".""Name"" AS Name,
                        COUNT(""Games"".""Id"") AS GameCount")
            .LeftJoin(gameJoin, gameFilter?.Parameters)
            .GroupBy(@"""QualityProfiles"".""Id"", ""QualityProfiles"".""Name""")
            .OrderBy(@"""QualityProfiles"".""Name""");
    }

    private SqlBuilder ContentFilesPerProfileBuilder(GameFilter gameFilter)
    {
        var builder = new SqlBuilder()
            .Select(@"""Games"".""QualityProfileId"" AS QualityProfileId,
                        COUNT(*) AS ContentFileCount,
                        COALESCE(SUM(COALESCE(""ContentFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .Join<ContentFile, Game>((f, s) => f.GameId == s.Id)
            .GroupBy(@"""Games"".""QualityProfileId""");

        if (gameFilter != null)
        {
            builder.Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private string GameHasTagExpression(string tagId)
    {
        return $@"EXISTS (SELECT 1 FROM json_each(COALESCE(""Games"".""Tags"", '[]')) AS ""gameTag"" WHERE ""gameTag"".""value"" = {tagId})";
    }

    private SqlBuilder TagsBuilder(GameFilter gameFilter)
    {
        // Filtering in the join keeps tags without matching game in the results
        var gameJoin = $@"""Games"" ON {GameHasTagExpression(@"""Tags"".""Id""")}";

        if (gameFilter != null)
        {
            gameJoin += $" AND {gameFilter.Condition}";
        }

        return new SqlBuilder()
            .Select(@"""Tags"".""Id"" AS TagId,
                        ""Tags"".""Label"" AS Label,
                        COUNT(""Games"".""Id"") AS GameCount")
            .LeftJoin(gameJoin, gameFilter?.Parameters)
            .GroupBy(@"""Tags"".""Id"", ""Tags"".""Label""")
            .OrderBy(@"""Tags"".""Label""");
    }

    private SqlBuilder ContentFilesPerTagBuilder(GameFilter gameFilter)
    {
        var builder = new SqlBuilder()
            .Select(@"""Tags"".""Id"" AS TagId,
                        COUNT(*) AS ContentFileCount,
                        COALESCE(SUM(COALESCE(""ContentFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .Join<ContentFile, Game>((f, s) => f.GameId == s.Id)
            .Join($@"""Tags"" ON {GameHasTagExpression(@"""Tags"".""Id""")}")
            .GroupBy(@"""Tags"".""Id""");

        if (gameFilter != null)
        {
            builder.Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder ContentFilesPerQualityBuilder(GameFilter gameFilter)
    {
        const string qualityExpression = @"CAST(JSON_EXTRACT(""ContentFiles"".""Quality"", '$.quality') AS INTEGER)";

        var builder = new SqlBuilder()
            .Select($@"{qualityExpression} AS QualityId,
                        COUNT(*) AS ContentFileCount,
                        COALESCE(SUM(COALESCE(""ContentFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .GroupBy(qualityExpression);

        if (gameFilter != null)
        {
            builder.Join<ContentFile, Game>((f, s) => f.GameId == s.Id)
                   .Where(gameFilter.Condition, gameFilter.Parameters);
        }

        return builder;
    }

    private class GameFilter
    {
        public string Condition { get; set; }
        public DynamicParameters Parameters { get; set; }
    }

    private class GameCounts
    {
        public int GameCount { get; set; }
        public int MonitoredGameCount { get; set; }
        public int ReleasedGameCount { get; set; }
        public int CancelledGameCount { get; set; }
        public int UpcomingGameCount { get; set; }
        public int DeletedGameCount { get; set; }
    }

    private class CompletedGameCounts
    {
        public int CompletedGameCount { get; set; }
    }

    private class PortCounts
    {
        public int PortCount { get; set; }
        public int CompletedPortCount { get; set; }
    }

    private class ContentCounts
    {
        public int TotalContentCount { get; set; }
        public int MonitoredContentCount { get; set; }
        public int DownloadedContentCount { get; set; }
        public int MissingContentCount { get; set; }
        public int UnreleasedContentCount { get; set; }
    }

    private class ContentFileCounts
    {
        public int ContentFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class QualityProfileCounts
    {
        public int QualityProfileId { get; set; }
        public string Name { get; set; }
        public int GameCount { get; set; }
    }

    private class QualityProfileFileCounts
    {
        public int QualityProfileId { get; set; }
        public int ContentFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class QualityCounts
    {
        public int QualityId { get; set; }
        public int ContentFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class TagCounts
    {
        public int TagId { get; set; }
        public string Label { get; set; }
        public int GameCount { get; set; }
    }

    private class TagFileCounts
    {
        public int TagId { get; set; }
        public int ContentFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }
}
