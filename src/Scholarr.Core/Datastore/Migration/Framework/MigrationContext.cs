using System;

namespace Scholarr.Core.Datastore.Migration.Framework
{
    public class MigrationContext
    {
        public static MigrationContext Current { get; set; }

        public MigrationType MigrationType { get; private set; }
        public long? DesiredVersion { get; set; }

        // For a file that is only a backup, so the log doesn't show an update
        public bool Quietly { get; set; }

        public Action<ScholarrMigrationBase> BeforeMigration { get; set; }

        public MigrationContext(MigrationType migrationType, long? desiredVersion = null)
        {
            MigrationType = migrationType;
            DesiredVersion = desiredVersion;
        }
    }
}
