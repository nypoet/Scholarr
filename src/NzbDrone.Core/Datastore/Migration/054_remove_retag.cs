using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Scholarr no longer writes tags into files (#60): no On Retag notification, no tag-writing
    // settings, and no "Retagged" history entries (event type 9).
    [Migration(162)]
    public class remove_retag : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Delete.Column("OnBookRetag").FromTable("Notifications");

            Execute.Sql(@"DELETE FROM ""Config"" WHERE ""Key"" IN ('writeaudiotags', 'scrubaudiotags', 'writebooktags', 'updatecovers', 'embedmetadata')");
            Execute.Sql(@"DELETE FROM ""History"" WHERE ""EventType"" = 9");
        }
    }
}
