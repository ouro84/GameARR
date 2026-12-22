namespace NzbDrone.Core.Datastore
{
    public class DatabaseConnectionInfo
    {
        public DatabaseConnectionInfo(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public string ConnectionString { get; }
    }
}
