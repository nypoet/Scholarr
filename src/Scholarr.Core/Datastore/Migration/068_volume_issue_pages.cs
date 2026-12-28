using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Where in the journal a paper is, for citations (#150). Filled at the next refresh.
    [Migration(176)]
    public class volume_issue_pages : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Works").AddColumn("Volume").AsString().Nullable()
                                .AddColumn("Issue").AsString().Nullable()
                                .AddColumn("Pages").AsString().Nullable();
        }
    }
}
