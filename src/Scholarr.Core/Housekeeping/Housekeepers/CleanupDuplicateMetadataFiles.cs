using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupDuplicateMetadataFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupDuplicateMetadataFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            DeleteDuplicateResearcherMetadata();
            DeleteDuplicateWorkMetadata();
            DeleteDuplicateWorkFileMetadata();
        }

        private void DeleteDuplicateResearcherMetadata()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                                 SELECT MIN(""Id"") FROM ""MetadataFiles""
                                 WHERE ""Type"" = 1
                                 GROUP BY ""ResearcherId"", ""Consumer""
                                 HAVING COUNT(""ResearcherId"") > 1
                             )");
        }

        private void DeleteDuplicateWorkMetadata()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                                 SELECT MIN(""Id"") FROM ""MetadataFiles""
                                 WHERE ""Type"" IN (2, 4)
                                 GROUP BY ""WorkId"", ""Consumer""
                                 HAVING COUNT(""WorkId"") > 1
                             )");
        }

        private void DeleteDuplicateWorkFileMetadata()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                                 SELECT MIN(""Id"") FROM ""MetadataFiles""
                                 WHERE ""Type"" IN (2, 4)
                                 GROUP BY ""WorkFileId"", ""Consumer""
                                 HAVING COUNT(""WorkFileId"") > 1
                             )");
        }
    }
}
