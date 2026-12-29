using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedPaperlessDocuments : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedPaperlessDocuments(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""PaperlessDocuments""
                             WHERE ""NotificationId"" NOT IN (SELECT ""Id"" FROM ""Notifications"")
                             OR ""WorkId"" NOT IN (SELECT ""Id"" FROM ""Works"")");
        }
    }
}
