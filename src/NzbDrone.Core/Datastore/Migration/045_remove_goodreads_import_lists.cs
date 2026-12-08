using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // The LazyLibrarian and Readarr import lists only supply Goodreads or BookInfo IDs, which
    // OpenAlex cannot match, so their code is removed. Delete any that were set up, with their
    // status rows; ORCID, OpenAlex and arXiv lists replace them in Phase 4.
    [Migration(045)]
    public class remove_goodreads_import_lists : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.Sql("DELETE FROM \"ImportListStatus\" WHERE \"ProviderId\" IN (SELECT \"Id\" FROM \"ImportLists\" WHERE \"Implementation\" IN ('LazyLibrarianImport', 'ReadarrImport'))");
            Execute.Sql("DELETE FROM \"ImportLists\" WHERE \"Implementation\" IN ('LazyLibrarianImport', 'ReadarrImport')");
        }
    }
}
