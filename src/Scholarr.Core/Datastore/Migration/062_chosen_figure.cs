using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // The figure picked for a paper's card (#125). Empty is the automatic choice.
    [Migration(170)]
    public class chosen_figure : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Books").AddColumn("Figure").AsInt32().Nullable();
        }
    }
}
