using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Preprints merged into their published paper (#100), with what a split needs to undo it (#101)
    [Migration(166)]
    public class work_merges : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("WorkMerges")
                .WithColumn("ForeignBookId").AsString().NotNullable().Unique()
                .WithColumn("MergedInto").AsString().NotNullable().Indexed()
                .WithColumn("Merged").AsDateTimeOffset().NotNullable()
                .WithColumn("Split").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("ReleaseDate").AsDateTimeOffset().Nullable()
                .WithColumn("Citekey").AsString().Nullable()
                .WithColumn("ForeignAuthorId").AsString().Nullable()
                .WithColumn("Monitored").AsBoolean().NotNullable()
                .WithColumn("MergedIntoMonitored").AsBoolean().NotNullable()
                .WithColumn("FileIds").AsString().NotNullable()
                .WithColumn("HistoryIds").AsString().NotNullable();
        }
    }
}
