using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // When an entry without a DOI was last looked up by title (#159)
    [Migration(178)]
    public class zotero_list_checked : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("ZoteroListEntries").AddColumn("CheckedAt").AsDateTimeOffset().Nullable();
        }
    }
}
