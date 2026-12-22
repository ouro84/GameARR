using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.GameStats
{
    public interface IGameStatisticsRepository
    {
        List<PortStatistics> GameStatistics();
        List<PortStatistics> GameStatistics(int gameId);
    }

    public class GameStatisticsRepository : IGameStatisticsRepository
    {
        private const string _selectContentsTemplate = "SELECT /**select**/ FROM \"Contents\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
        private const string _selectContentFilesTemplate = "SELECT /**select**/ FROM \"EpisodeFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

        private readonly IMainDatabase _database;

        public GameStatisticsRepository(IMainDatabase database)
        {
            _database = database;
        }

        public List<PortStatistics> GameStatistics()
        {
            var time = DateTime.UtcNow;
            return MapResults(Query(ContentsBuilder(time), _selectContentsTemplate),
                Query(ContentFilesBuilder(), _selectContentFilesTemplate));
        }

        public List<PortStatistics> GameStatistics(int gameId)
        {
            var time = DateTime.UtcNow;

            return MapResults(Query(ContentsBuilder(time).Where<Content>(x => x.GameId == gameId), _selectContentsTemplate),
                Query(ContentFilesBuilder().Where<EpisodeFile>(x => x.SeriesId == gameId), _selectContentFilesTemplate));
        }

        private List<PortStatistics> MapResults(List<PortStatistics> contentsResult, List<PortStatistics> filesResult)
        {
            contentsResult.ForEach(e =>
            {
                var file = filesResult.SingleOrDefault(f => f.GameId == e.GameId && f.PlatformId == e.PlatformId);

                e.SizeOnDisk = file?.SizeOnDisk ?? 0;
                e.ReleaseGroupsString = file?.ReleaseGroupsString;
                e.ReleaseTypesString = file?.ReleaseTypesString;
                e.ContentFileQualitiesString = file?.ContentFileQualitiesString;
            });

            return contentsResult;
        }

        private List<PortStatistics> Query(SqlBuilder builder, string template)
        {
            var sql = builder.AddTemplate(template).LogQuery();

            using (var conn = _database.OpenConnection())
            {
                return conn.Query<PortStatistics>(sql.RawSql, sql.Parameters).ToList();
            }
        }

        private SqlBuilder ContentsBuilder(DateTime currentDate)
        {
            var parameters = new DynamicParameters();
            parameters.Add("currentDate", currentDate, null);

            return new SqlBuilder()
            .Select(@"""Contents"".""GameId"" AS GameId,
                             ""Contents"".""PlatformId"" AS PlatformId,
                             COUNT(*) AS TotalContentCount,
                             SUM(CASE WHEN (""Monitored"" = 1 AND ""ReleaseDate"" <= @currentDate) OR ""EpisodeFileId"" > 0 THEN 1 ELSE 0 END) AS ContentCount,
                             SUM(CASE WHEN ""EpisodeFileId"" > 0 THEN 1 ELSE 0 END) AS ContentFileCount,
                             SUM(CASE WHEN ""Monitored"" = 1 THEN 1 ELSE 0 END) AS MonitoredContentCount,
                             MIN(CASE WHEN ""ReleaseDate"" < @currentDate OR ""Monitored"" = 0 THEN NULL ELSE ""ReleaseDate"" END) AS NextAiringString,
                             MAX(CASE WHEN ""ReleaseDate"" >= @currentDate OR ""Monitored"" = 0 THEN NULL ELSE ""ReleaseDate"" END) AS PreviousAiringString,
                             MAX(""ReleaseDate"") AS LastAiredString",
                parameters)
            .GroupBy<Content>(x => x.GameId)
            .GroupBy<Content>(x => x.PlatformId);
        }

        private SqlBuilder ContentFilesBuilder()
        {
            return new SqlBuilder()
                .Select(@"""SeriesId"" AS GameId,
                            ""SeasonNumber"" AS PlatformId,
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            GROUP_CONCAT(""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            GROUP_CONCAT(""ReleaseType"", '|') AS ReleaseTypesString,
                            GROUP_CONCAT(JSON_EXTRACT(""Quality"", '$.quality'), '|') AS ContentFileQualitiesString")
                .GroupBy<EpisodeFile>(x => x.SeriesId)
                .GroupBy<EpisodeFile>(x => x.SeasonNumber);
        }
    }
}
