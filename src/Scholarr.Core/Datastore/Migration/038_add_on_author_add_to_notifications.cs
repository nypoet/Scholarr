using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    [Migration(038)]
    public class add_on_author_added_to_notifications : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Notifications").AddColumn("OnAuthorAdded").AsBoolean().WithDefaultValue(false);
        }
    }
}
