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
            mapper.Execute(@"DELETE FROM ""WorkVersions""
                             WHERE ""Id"" IN (
                             SELECT ""WorkVersions"".""Id"" FROM ""WorkVersions""
                             LEFT OUTER JOIN ""Works""
                             ON ""WorkVersions"".""WorkId"" = ""Works"".""Id""
                             WHERE ""Works"".""Id"" IS NULL)");
        }
    }
}
