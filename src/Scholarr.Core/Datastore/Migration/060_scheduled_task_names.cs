using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Scheduled tasks are stored under their class name, and the namespace changed (#109). Without
    // this they would be made again and lose when they last ran.
    [Migration(168)]
    public class scheduled_task_names : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.Sql("UPDATE \"ScheduledTasks\" SET \"TypeName\" = REPLACE(\"TypeName\", 'NzbDrone.', 'Scholarr.') WHERE \"TypeName\" LIKE 'NzbDrone.%'");
        }
    }
}
