using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();

            // Unlink where works no longer exists
            mapper.Execute(@"UPDATE ""WorkFiles""
                             SET ""VersionId"" = 0
                             WHERE ""Id"" IN (
                             SELECT ""WorkFiles"".""Id"" FROM ""WorkFiles""
                             LEFT OUTER JOIN ""WorkVersions""
                             ON ""WorkFiles"".""VersionId"" = ""WorkVersions"".""Id""
                             WHERE ""WorkVersions"".""Id"" IS NULL)");
        }
    }
}
