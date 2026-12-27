using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkAuthors : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkAuthors(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""WorkAuthors""
                             WHERE ""BookId"" NOT IN (SELECT ""Id"" FROM ""Books"")");
        }
    }
}
