using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedContentFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedContentFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""ContentFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""ContentFiles"".""Id"" FROM ""ContentFiles""
                                     LEFT OUTER JOIN ""Contents""
                                     ON ""ContentFiles"".""Id"" = ""Contents"".""ContentFileId""
                                     WHERE ""Contents"".""Id"" IS NULL)");
        }
    }
}
