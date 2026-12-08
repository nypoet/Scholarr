using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Stores each work's type (from OpenAlex) and lets metadata profiles skip types. Every profile
    // except "None" (marked by an impossible popularity of 1e10) starts with the same skip list as
    // a new install: records that are not research output. Existing works get their type at their
    // next refresh; until then they are kept.
    [Migration(042)]
    public class work_type : NzbDroneMigrationBase
    {
        public const string DefaultSkipWorkTypes = "[\"erratum\",\"retraction\",\"paratext\",\"peer-review\",\"grant\",\"supplementary-materials\",\"libguides\"]";

        protected override void MainDbUpgrade()
        {
            Alter.Table("Books").AddColumn("WorkType").AsString().Nullable();
            Alter.Table("MetadataProfiles").AddColumn("SkipWorkTypes").AsString().NotNullable().WithDefaultValue("[]");

            Execute.Sql($"UPDATE \"MetadataProfiles\" SET \"SkipWorkTypes\" = '{DefaultSkipWorkTypes}' WHERE \"MinPopularity\" < 1e10");
        }
    }
}
