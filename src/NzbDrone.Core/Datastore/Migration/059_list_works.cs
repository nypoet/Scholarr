using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Which of a researcher's works a refresh brings in (#106); 0 is all of them
    [Migration(167)]
    public class list_works : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Authors").AddColumn("ListWorks").AsInt32().NotNullable().WithDefaultValue(0);
        }
    }
}
