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
                mapper.Execute(@"UPDATE ""Editions""
                                SET ""Monitored"" = true
                                WHERE ""Id"" IN (
                                    SELECT MIN(""Id"")
                                    FROM ""Editions""
                                    WHERE ""Monitored"" = true
                                    GROUP BY ""BookId""
                                    HAVING COUNT(""BookId"") > 1
                                )");
            }
            else
            {
                mapper.Execute(@"UPDATE ""Editions""
                                SET ""Monitored"" = 0
                                WHERE ""Id"" IN (
                                    SELECT MIN(""Id"")
                                    FROM ""Editions""
                                    WHERE ""Monitored"" = 1
                                    GROUP BY ""BookId""
                                    HAVING COUNT(""BookId"") > 1
                                )");
            }
        }
    }
}
