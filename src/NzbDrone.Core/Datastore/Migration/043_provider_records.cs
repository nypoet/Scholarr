using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Saves what providers other than OpenAlex said about each work, so values that fill OpenAlex's
    // gaps survive every refresh without asking again, and records on each work which values did
    // not come from OpenAlex.
    [Migration(043)]
    public class provider_records : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("ProviderRecords")
                .WithColumn("Provider").AsString().NotNullable()
                .WithColumn("Identifier").AsString().NotNullable()
                .WithColumn("Found").AsBoolean().NotNullable()
                .WithColumn("Checked").AsDateTimeOffset().NotNullable()
                .WithColumn("ReleaseDate").AsDateTimeOffset().Nullable()
                .WithColumn("WorkType").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("Publisher").AsString().Nullable()
                .WithColumn("PageCount").AsInt32().NotNullable().WithDefaultValue(0);

            Create.Index().OnTable("ProviderRecords")
                .OnColumn("Provider").Ascending()
                .OnColumn("Identifier").Ascending()
                .WithOptions().Unique();

            Alter.Table("Books").AddColumn("MetadataSources").AsString().NotNullable().WithDefaultValue("{}");
        }
    }
}
