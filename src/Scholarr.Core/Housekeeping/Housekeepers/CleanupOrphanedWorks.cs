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
            mapper.Execute(@"DELETE FROM ""Books""
                             WHERE ""Id"" IN (
                             SELECT ""Books"".""Id"" FROM ""Books""
                             LEFT OUTER JOIN ""Authors""
                             ON ""Books"".""AuthorMetadataId"" = ""Authors"".""AuthorMetadataId""
                             WHERE ""Authors"".""Id"" IS NULL)");
        }
    }
}
