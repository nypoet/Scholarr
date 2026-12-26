using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Books
{
    public interface IWorkAuthorRepository : IBasicRepository<WorkAuthor>
    {
        List<WorkAuthor> GetByBooks(List<int> bookIds);
        void Save(List<Book> books);
    }

    public class WorkAuthorRepository : BasicRepository<WorkAuthor>, IWorkAuthorRepository
    {
        // Every (work, library researcher) pair once: the home researcher, and each author the paper lists (#90)
        public const string LinksSql = @"SELECT ""Id"" AS ""BookId"", ""AuthorMetadataId"" FROM ""Books""
            UNION
            SELECT ""WorkAuthors"".""BookId"", ""AuthorMetadata"".""Id"" FROM ""WorkAuthors""
            JOIN ""AuthorMetadata"" ON ""AuthorMetadata"".""ForeignAuthorId"" = ""WorkAuthors"".""ForeignAuthorId""";

        // The works with at least one monitored library researcher (#92)
        public const string MonitoredSql = @"SELECT ""Links"".""BookId"" FROM (" + LinksSql + @") ""Links""
            JOIN ""Authors"" ""Linked"" ON ""Linked"".""AuthorMetadataId"" = ""Links"".""AuthorMetadataId"" WHERE ""Linked"".""Monitored""";

        // Limits a query on Books to wanted works: switched on, with a monitored researcher
        public const string WantedSql = @"(""Books"".""Monitored"" AND ""Books"".""Id"" IN (" + MonitoredSql + "))";

        private const string SelectTemplate = "SELECT /**select**/ FROM \"WorkAuthors\" /**leftjoin**/ /**where**/";

        public WorkAuthorRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkAuthor> GetByBooks(List<int> bookIds)
        {
            return Query(_database, bookIds);
        }

        // Limits a query on Books to a researcher's works, shared ones included
        public static string LinkedTo(int authorId)
        {
            return $@"""Books"".""Id"" IN (SELECT ""Links"".""BookId"" FROM ({LinksSql}) ""Links""
                JOIN ""Authors"" ""Linked"" ON ""Linked"".""AuthorMetadataId"" = ""Links"".""AuthorMetadataId"" WHERE ""Linked"".""Id"" = {authorId})";
        }

        // In the paper's order, each with its researcher in the library
        public static List<WorkAuthor> Query(IDatabase database, List<int> bookIds)
        {
            if (!bookIds.Any())
            {
                return new List<WorkAuthor>();
            }

            var sql = new SqlBuilder(database.DatabaseType)
                .Select("\"WorkAuthors\".*, \"Authors\".\"Id\" AS \"AuthorId\"")
                .LeftJoin<WorkAuthor, AuthorMetadata>((w, m) => w.ForeignAuthorId == m.ForeignAuthorId)
                .LeftJoin<AuthorMetadata, Author>((m, a) => m.Id == a.AuthorMetadataId)
                .Where<WorkAuthor>(w => bookIds.Contains(w.BookId))
                .AddTemplate(SelectTemplate)
                .LogQuery();

            using var conn = database.OpenConnection();

            return conn.Query<WorkAuthor>(sql.RawSql, (object)sql.Parameters).OrderBy(w => w.BookId).ThenBy(w => w.Position).ToList();
        }

        // Replaces the authors of the works that bring a list which differs from the stored one.
        // A work without a list keeps what it has.
        public void Save(List<Book> books)
        {
            var withAuthors = books.Where(b => b.WorkAuthors?.IsLoaded == true && b.WorkAuthors.Value?.Any() == true).DistinctBy(b => b.Id).ToList();
            var stored = GetByBooks(withAuthors.Select(b => b.Id).ToList()).ToLookup(w => w.BookId);

            var changed = withAuthors
                .Where(b => stored[b.Id].Count() != b.WorkAuthors.Value.Count || !stored[b.Id].Zip(b.WorkAuthors.Value).All(x => x.First.SameAs(x.Second)))
                .ToList();

            if (!changed.Any())
            {
                return;
            }

            DeleteMany(changed.SelectMany(b => stored[b.Id]).ToList());
            InsertMany(changed.SelectMany(b => b.WorkAuthors.Value.Select(w => new WorkAuthor
            {
                BookId = b.Id,
                Position = w.Position,
                Name = w.Name,
                ForeignAuthorId = w.ForeignAuthorId,
                Orcid = w.Orcid
            })).ToList());
        }
    }
}
