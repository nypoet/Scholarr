using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkVersions : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkVersions(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""Editions""
                             WHERE ""Id"" IN (
                             SELECT ""Editions"".""Id"" FROM ""Editions""
                             LEFT OUTER JOIN ""Books""
                             ON ""Editions"".""BookId"" = ""Books"".""Id""
                             WHERE ""Books"".""Id"" IS NULL)");
        }
    }
}
