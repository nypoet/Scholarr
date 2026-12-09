using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Metadata profiles for papers (#45): publication-year limits and a minimum citation count
    // (off by default, with a 2-year exemption for new works). Readarr's book options (ISBN,
    // parts and sets, secondary series, popularity) are switched off; popularity stays only as
    // the marker of the empty "None" profile (1e10).
    [Migration(048)]
    public class profile_years_and_citations : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("MetadataProfiles")
                .AddColumn("MinYear").AsInt32().Nullable()
                .AddColumn("MaxYear").AsInt32().Nullable()
                .AddColumn("MinCitations").AsInt32().WithDefaultValue(0)
                .AddColumn("CitationGraceYears").AsInt32().WithDefaultValue(2);

            Update.Table("MetadataProfiles")
                .Set(new { SkipMissingIsbn = false, SkipPartsAndSets = false, SkipSeriesSecondary = false })
                .AllRows();

            Execute.Sql("UPDATE \"MetadataProfiles\" SET \"MinPopularity\" = 0 WHERE \"MinPopularity\" < 1000000000");
        }
    }
}
