using System.Data;
using FluentMigrator;
using NLog;
using NzbDrone.Common.Instrumentation;

namespace NzbDrone.Core.Datastore.Migration
{
    [Maintenance(MigrationStage.BeforeAll, TransactionBehavior.None)]
    public class DatabaseEngineVersionCheck : ForwardOnlyMigration
    {
        protected readonly Logger _logger;

        public DatabaseEngineVersionCheck()
        {
            _logger = NzbDroneLogger.GetLogger(this);
        }

        public override void Up()
        {
            Execute.WithConnection(LogSqliteVersion);
        }

        private void LogSqliteVersion(IDbConnection conn, IDbTransaction tran)
        {
            using (var versionCmd = conn.CreateCommand())
            {
                versionCmd.Transaction = tran;
                versionCmd.CommandText = "SELECT sqlite_version();";

                using (var reader = versionCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var version = reader.GetString(0);

                        _logger.Info("SQLite {0}", version);
                    }
                }
            }
        }
    }
}
