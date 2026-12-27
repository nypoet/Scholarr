using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Researcher numbers from OpenAlex (#59). Empty, not 0, until each researcher's next refresh.
    [Migration(169)]
    public class researcher_stats : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("AuthorMetadata")
                .AddColumn("CitationCount").AsInt32().Nullable()
                .AddColumn("HIndex").AsInt32().Nullable()
                .AddColumn("I10Index").AsInt32().Nullable();
        }
    }
}
