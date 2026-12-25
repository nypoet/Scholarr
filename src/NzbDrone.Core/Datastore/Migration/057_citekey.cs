using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Each work's citation key (#89). CitekeyService fills in existing works at the next start.
    [Migration(165)]
    public class citekey : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Books").AddColumn("Citekey").AsString().Nullable();
            Create.Index().OnTable("Books").OnColumn("Citekey").Unique();
        }
    }
}
