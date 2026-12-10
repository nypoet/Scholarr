using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Every work takes the best available Version (#64): any copy may be grabbed and imported, and
    // the monitored Version follows the imported file. Edit work → Version pins one copy instead.
    // Readarr left this switch ("Automatically switch edition") off for works added with a researcher.
    [Migration(160)]
    public class best_available_version : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.Sql(@"UPDATE ""Books"" SET ""AnyEditionOk"" = 1");
        }
    }
}
