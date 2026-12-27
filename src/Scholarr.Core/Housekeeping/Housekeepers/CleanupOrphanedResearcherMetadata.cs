using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedResearcherMetadata : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedResearcherMetadata(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""ResearcherMetadata""
                             WHERE ""Id"" IN (
                             SELECT ""ResearcherMetadata"".""Id"" FROM ""ResearcherMetadata""
                             LEFT OUTER JOIN ""Works"" ON ""Works"".""ResearcherMetadataId"" = ""ResearcherMetadata"".""Id""
                             LEFT OUTER JOIN ""Researchers"" ON ""Researchers"".""ResearcherMetadataId"" = ""ResearcherMetadata"".""Id""
                             WHERE ""Works"".""Id"" IS NULL AND ""Researchers"".""Id"" IS NULL)");
        }
    }
}
