using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    [Migration(004)]
    public class rename_supports_on_track_retag : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Rename.Column("OnTrackRetag").OnTable("Notifications").To("OnBookRetag");
        }
    }
}
