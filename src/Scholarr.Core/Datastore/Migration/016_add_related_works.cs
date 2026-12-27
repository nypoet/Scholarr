using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    [Migration(16)]
    public class AddRelatedBooks : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Books").AddColumn("RelatedBooks").AsString().WithDefaultValue("[]");
        }
    }
}
