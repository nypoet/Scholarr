using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorks : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorks(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""Works""
                             WHERE ""Id"" IN (
                             SELECT ""Works"".""Id"" FROM ""Works""
                             LEFT OUTER JOIN ""Researchers""
                             ON ""Works"".""ResearcherMetadataId"" = ""Researchers"".""ResearcherMetadataId""
                             WHERE ""Researchers"".""Id"" IS NULL)");
        }
    }
}
