using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // What was in a Zotero collection before its import list was set up (#158)
    [Migration(177)]
    public class zotero_list : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("ZoteroListEntries")
                .WithColumn("ImportListId").AsInt32().Indexed()
                .WithColumn("Key").AsString();
        }
    }
}
