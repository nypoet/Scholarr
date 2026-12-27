using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Saves arXiv's author comment ("33 pages, 9 figures") with its answer about a work
    [Migration(044)]
    public class provider_record_comment : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("ProviderRecords").AddColumn("Comment").AsString().Nullable();
        }
    }
}
