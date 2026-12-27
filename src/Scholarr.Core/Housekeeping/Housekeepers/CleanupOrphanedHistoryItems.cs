using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedHistoryItems : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedHistoryItems(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            CleanupOrphanedByResearcher();
            CleanupOrphanedByWork();
        }

        private void CleanupOrphanedByResearcher()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""History""
                             WHERE ""Id"" IN (
                             SELECT ""History"".""Id"" FROM ""History""
                             LEFT OUTER JOIN ""Researchers""
                             ON ""History"".""ResearcherId"" = ""Researchers"".""Id""
                             WHERE ""Researchers"".""Id"" IS NULL)");
        }

        private void CleanupOrphanedByWork()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""History""
                             WHERE ""Id"" IN (
                             SELECT ""History"".""Id"" FROM ""History""
                             LEFT OUTER JOIN ""Works""
                             ON ""History"".""WorkId"" = ""Works"".""Id""
                             WHERE ""Works"".""Id"" IS NULL)");
        }
    }
}
