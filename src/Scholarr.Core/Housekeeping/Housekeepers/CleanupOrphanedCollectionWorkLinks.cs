using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedCollectionWorkLinks : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedCollectionWorkLinks(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""CollectionWorkLink""
                            WHERE ""Id"" IN (
                            SELECT ""CollectionWorkLink"".""Id"" FROM ""CollectionWorkLink""
                            LEFT OUTER JOIN ""Works""
                            ON ""CollectionWorkLink"".""WorkId"" = ""Works"".""Id""
                            WHERE ""Works"".""Id"" IS NULL)");

            mapper.Execute(@"DELETE FROM ""CollectionWorkLink""
                             WHERE ""Id"" IN (
                             SELECT ""CollectionWorkLink"".""Id"" FROM ""CollectionWorkLink""
                             LEFT OUTER JOIN ""Collections""
                             ON ""CollectionWorkLink"".""CollectionId"" = ""Collections"".""Id""
                             WHERE ""Collections"".""Id"" IS NULL)");
        }
    }
}
