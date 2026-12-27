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
            mapper.Execute(@"UPDATE ""BookFiles""
                             SET ""EditionId"" = 0
                             WHERE ""Id"" IN (
                             SELECT ""BookFiles"".""Id"" FROM ""BookFiles""
                             LEFT OUTER JOIN ""Editions""
                             ON ""BookFiles"".""EditionId"" = ""Editions"".""Id""
                             WHERE ""Editions"".""Id"" IS NULL)");
        }
    }
}
