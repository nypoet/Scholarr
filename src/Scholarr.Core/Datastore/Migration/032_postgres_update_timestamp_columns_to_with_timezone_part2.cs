using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    [Migration(032)]
    public class postgres_update_timestamp_columns_to_with_timezone_part2 : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("DownloadHistory").AlterColumn("Date").AsDateTimeOffset().Nullable();
            Alter.Table("ImportListStatus").AlterColumn("LastInfoSync").AsDateTimeOffset().Nullable();
        }
    }
}
