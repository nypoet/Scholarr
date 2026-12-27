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
        private const string _selectTemplate = "SELECT /**select**/ FROM \"Editions\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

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
            .Select($@"""Authors"".""Id"" AS ""AuthorId"",
                     ""Books"".""Id"" AS ""BookId"",
                     MIN(""Home"".""Id"") AS ""HomeAuthorId"",
                     SUM(COALESCE(""BookFiles"".""Size"", 0)) AS ""SizeOnDisk"",
                     1 AS ""TotalBookCount"",
                     CASE WHEN MIN(""BookFiles"".""Id"") IS NULL THEN 0 ELSE 1 END AS ""AvailableBookCount"",
                     CASE WHEN (""Books"".""Monitored"" = {trueIndicator} AND (""Books"".""ReleaseDate"" < @currentDate) OR ""Books"".""ReleaseDate"" IS NULL) OR MIN(""BookFiles"".""Id"") IS NOT NULL THEN 1 ELSE 0 END AS ""BookCount"",
                     CASE WHEN MIN(""BookFiles"".""Id"") IS NULL THEN 0 ELSE COUNT(""BookFiles"".""Id"") END AS ""BookFileCount""")
            .Join<WorkVersion, Work>((e, b) => e.BookId == b.Id)
            .Join($"({WorkAuthorRepository.LinksSql}) \"Links\" ON \"Links\".\"BookId\" = \"Books\".\"Id\"")
            .Join("\"Authors\" ON \"Authors\".\"AuthorMetadataId\" = \"Links\".\"AuthorMetadataId\"")
            .Join("\"Authors\" \"Home\" ON \"Home\".\"AuthorMetadataId\" = \"Books\".\"AuthorMetadataId\"")
            .LeftJoin<WorkVersion, WorkFile>((t, f) => t.Id == f.EditionId)
            .Where<WorkVersion>(x => x.Monitored == true)
            .GroupBy<Researcher>(x => x.Id)
            .GroupBy<Work>(x => x.Id)
            .AddParameters(new Dictionary<string, object> { { "currentDate", DateTime.UtcNow } });
        }
    }
}
