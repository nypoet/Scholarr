using Dapper;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class FixMultipleMonitoredWorkVersions : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public FixMultipleMonitoredWorkVersions(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();

            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                mapper.Execute(@"UPDATE ""WorkVersions""
                                SET ""Monitored"" = true
                                WHERE ""Id"" IN (
                                    SELECT MIN(""Id"")
                                    FROM ""WorkVersions""
                                    WHERE ""Monitored"" = true
                                    GROUP BY ""WorkId""
                                    HAVING COUNT(""WorkId"") > 1
                                )");
            }
            else
            {
                mapper.Execute(@"UPDATE ""WorkVersions""
                                SET ""Monitored"" = 0
                                WHERE ""Id"" IN (
                                    SELECT MIN(""Id"")
                                    FROM ""WorkVersions""
                                    WHERE ""Monitored"" = 1
                                    GROUP BY ""WorkId""
                                    HAVING COUNT(""WorkId"") > 1
                                )");
            }
        }
    }
}
