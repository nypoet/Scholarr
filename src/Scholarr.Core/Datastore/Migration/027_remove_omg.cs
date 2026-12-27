using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    [Migration(027)]
    public class remove_omg : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Delete.FromTable("Indexers").Row(new { Implementation = "Omgwtfnzbs" });
            Delete.FromTable("Indexers").Row(new { Implementation = "Rarbg" });
        }
    }
}
