using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedContents : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedContents(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""Contents""
                                     WHERE ""Id"" IN (
                                     SELECT ""Contents"".""Id"" FROM ""Contents""
                                     LEFT OUTER JOIN ""Games""
                                     ON ""Contents"".""GameId"" = ""Games"".""Id""
                                     WHERE ""Games"".""Id"" IS NULL)");
        }
    }
}
