using System;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Every author of a work, in the paper's order (#87). Existing works are marked as due, so their
    // authors arrive at their researcher's next refresh rather than up to 60 days later.
    [Migration(164)]
    public class work_authors : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("WorkAuthors")
                .WithColumn("BookId").AsInt32().NotNullable()
                .WithColumn("Position").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("ForeignAuthorId").AsString().Nullable().Indexed()
                .WithColumn("Orcid").AsString().Nullable();

            Create.Index().OnTable("WorkAuthors").OnColumn("BookId").Ascending().OnColumn("Position").Ascending().WithOptions().Unique();

            Alter.Table("Books").AddColumn("WorkAuthorsTruncated").AsBoolean().WithDefaultValue(false);

            Update.Table("Books").Set(new { LastInfoSync = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).AllRows();
        }
    }
}
