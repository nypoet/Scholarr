using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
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
