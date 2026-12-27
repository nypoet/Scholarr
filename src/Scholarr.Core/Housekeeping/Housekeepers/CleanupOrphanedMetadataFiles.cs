using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedMetadataFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedMetadataFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            DeleteOrphanedByResearcher();
            DeleteOrphanedByWork();
            DeleteOrphanedByTrackFile();
            DeleteWhereWorkIdIsZero();
            DeleteWhereTrackFileIsZero();
        }

        private void DeleteOrphanedByResearcher()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                             SELECT ""MetadataFiles"".""Id"" FROM ""MetadataFiles""
                             LEFT OUTER JOIN ""Researchers""
                             ON ""MetadataFiles"".""ResearcherId"" = ""Researchers"".""Id""
                             WHERE ""Researchers"".""Id"" IS NULL)");
        }

        private void DeleteOrphanedByWork()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                             SELECT ""MetadataFiles"".""Id"" FROM ""MetadataFiles""
                             LEFT OUTER JOIN ""Works""
                             ON ""MetadataFiles"".""WorkId"" = ""Works"".""Id""
                             WHERE ""MetadataFiles"".""WorkId"" > 0
                             AND ""Works"".""Id"" IS NULL)");
        }

        private void DeleteOrphanedByTrackFile()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                             SELECT ""MetadataFiles"".""Id"" FROM ""MetadataFiles""
                             LEFT OUTER JOIN ""WorkFiles""
                             ON ""MetadataFiles"".""WorkFileId"" = ""WorkFiles"".""Id""
                             WHERE ""MetadataFiles"".""WorkFileId"" > 0
                             AND ""WorkFiles"".""Id"" IS NULL)");
        }

        private void DeleteWhereWorkIdIsZero()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                             SELECT ""Id"" FROM ""MetadataFiles""
                             WHERE ""Type"" IN (2, 4)
                             AND ""WorkId"" = 0)");
        }

        private void DeleteWhereTrackFileIsZero()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                             WHERE ""Id"" IN (
                             SELECT ""Id"" FROM ""MetadataFiles""
                             WHERE ""Type"" IN (2, 4)
                             AND ""WorkFileId"" = 0)");
        }
    }
}
