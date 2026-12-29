using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedZoteroListEntries : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedZoteroListEntries(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""ZoteroListEntries""
                             WHERE ""Id"" IN (
                             SELECT ""ZoteroListEntries"".""Id"" FROM ""ZoteroListEntries""
                             LEFT OUTER JOIN ""ImportLists""
                             ON ""ZoteroListEntries"".""ImportListId"" = ""ImportLists"".""Id""
                             WHERE ""ImportLists"".""Id"" IS NULL)");
        }
    }
}
