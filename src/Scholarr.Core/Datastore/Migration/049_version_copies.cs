using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // One Version per copy of a work (#62): its version type, arXiv version, PDF link, licence and
    // whether it is open access. Existing Versions are keyed by the work ID; the next refresh
    // replaces them with one per copy and moves their files across.
    [Migration(049)]
    public class version_copies : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Editions")
                .AddColumn("VersionType").AsInt32().WithDefaultValue(0)
                .AddColumn("ArxivVersion").AsInt32().Nullable()
                .AddColumn("PdfUrl").AsString().Nullable()
                .AddColumn("License").AsString().Nullable()
                .AddColumn("IsOpenAccess").AsBoolean().WithDefaultValue(false);
        }
    }
}
