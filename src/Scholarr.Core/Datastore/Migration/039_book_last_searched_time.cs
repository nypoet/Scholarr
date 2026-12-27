using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    [Migration(039)]
    public class book_last_searched_time : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Books").AddColumn("LastSearchTime").AsDateTimeOffset().Nullable();
        }
    }
}
