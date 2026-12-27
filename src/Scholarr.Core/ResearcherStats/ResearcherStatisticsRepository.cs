using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.ResearcherStats
{
    public interface IResearcherStatisticsRepository
    {
        List<WorkStatistics> ResearcherStatistics();
        List<WorkStatistics> ResearcherStatistics(int researcherId);
    }

    public class ResearcherStatisticsRepository : IResearcherStatisticsRepository
    {
        private const string _selectTemplate = "SELECT /**select**/ FROM \"WorkVersions\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

        private readonly IMainDatabase _database;

        public ResearcherStatisticsRepository(IMainDatabase database)
        {
            _database = database;
        }

        public List<WorkStatistics> ResearcherStatistics()
        {
            return Query(Builder());
        }

        public List<WorkStatistics> ResearcherStatistics(int researcherId)
        {
            return Query(Builder().Where<Researcher>(x => x.Id == researcherId));
        }

        private List<WorkStatistics> Query(SqlBuilder builder)
        {
            var sql = builder.AddTemplate(_selectTemplate).LogQuery();

            using (var conn = _database.OpenConnection())
            {
                return conn.Query<WorkStatistics>(sql.RawSql, sql.Parameters).ToList();
            }
        }

        private SqlBuilder Builder()
        {
            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

            return new SqlBuilder(_database.DatabaseType)
            .Select($@"""Researchers"".""Id"" AS ""ResearcherId"",
                     ""Works"".""Id"" AS ""WorkId"",
                     MIN(""Home"".""Id"") AS ""HomeResearcherId"",
                     SUM(COALESCE(""WorkFiles"".""Size"", 0)) AS ""SizeOnDisk"",
                     1 AS ""TotalWorkCount"",
                     CASE WHEN MIN(""WorkFiles"".""Id"") IS NULL THEN 0 ELSE 1 END AS ""AvailableWorkCount"",
                     CASE WHEN (""Works"".""Monitored"" = {trueIndicator} AND (""Works"".""ReleaseDate"" < @currentDate) OR ""Works"".""ReleaseDate"" IS NULL) OR MIN(""WorkFiles"".""Id"") IS NOT NULL THEN 1 ELSE 0 END AS ""WorkCount"",
                     CASE WHEN MIN(""WorkFiles"".""Id"") IS NULL THEN 0 ELSE COUNT(""WorkFiles"".""Id"") END AS ""WorkFileCount""")
            .Join<WorkVersion, Work>((e, b) => e.WorkId == b.Id)
            .Join($"({WorkAuthorRepository.LinksSql}) \"Links\" ON \"Links\".\"WorkId\" = \"Works\".\"Id\"")
            .Join("\"Researchers\" ON \"Researchers\".\"ResearcherMetadataId\" = \"Links\".\"ResearcherMetadataId\"")
            .Join("\"Researchers\" \"Home\" ON \"Home\".\"ResearcherMetadataId\" = \"Works\".\"ResearcherMetadataId\"")
            .LeftJoin<WorkVersion, WorkFile>((t, f) => t.Id == f.VersionId)
            .Where<WorkVersion>(x => x.Monitored == true)
            .GroupBy<Researcher>(x => x.Id)
            .GroupBy<Work>(x => x.Id)
            .AddParameters(new Dictionary<string, object> { { "currentDate", DateTime.UtcNow } });
        }
    }
}
