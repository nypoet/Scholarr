using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Which of a researcher's works a refresh brings in (#106); 0 is all of them
    [Migration(167)]
    public class list_works : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Authors").AddColumn("ListWorks").AsInt32().NotNullable().WithDefaultValue(0);
        }
    }
}
