namespace NzbDrone.Core.Datastore.Migration.Framework
{
    public class MigrationContext
    {
        public static MigrationContext Current { get; set; }

        public MigrationType MigrationType { get; private set; }

        public MigrationContext(MigrationType migrationType)
        {
            MigrationType = migrationType;
        }
    }
}
