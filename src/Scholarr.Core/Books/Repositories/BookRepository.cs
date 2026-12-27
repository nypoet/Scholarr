using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Books
{
    public interface IBookRepository : IBasicRepository<Book>
    {
        List<Book> GetBooks(int authorId);
        List<Book> GetLinkedBooks(int authorId);
        Dictionary<int, Book> GetLastBooks(IEnumerable<int> authorMetadataIds);
        Dictionary<int, Book> GetNextBooks(IEnumerable<int> authorMetadataIds);
        List<Book> GetBooksByAuthorMetadataId(int authorMetadataId);
        List<Book> GetBooksForRefresh(int authorMetadataId, List<string> foreignIds);
        List<Book> GetBooksByFileIds(IEnumerable<int> fileIds);
        Book FindByTitle(int authorMetadataId, string title);
        Book FindById(string foreignBookId);
        Book FindBySlug(string titleSlug);
        PagingSpec<Book> BooksWithoutFiles(PagingSpec<Book> pagingSpec);
        PagingSpec<Book> BooksWhereCutoffUnmet(PagingSpec<Book> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff);
        List<Book> BooksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored);
        List<Book> BooksFoundBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored);
        List<Book> BooksWithArxivVersionBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored);
        List<Book> AuthorBooksBetweenDates(Author author, DateTime startDate, DateTime endDate, bool includeUnmonitored);
        void SetMonitoredFlat(Book book, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        List<Book> GetAuthorBooksWithFiles(Author author);
        List<Book> GetLinkedBooksWithFiles(int authorId);
        List<int> WithMonitoredAuthor(IEnumerable<int> bookIds);
        Dictionary<int, string> GetCitekeys();
    }

    public class BookRepository : BasicRepository<Book>, IBookRepository
    {
        public BookRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public Dictionary<int, string> GetCitekeys()
        {
            using var conn = _database.OpenConnection();

            return conn.Query<(int Id, string Citekey)>("SELECT \"Id\", \"Citekey\" FROM \"Books\" WHERE \"Citekey\" IS NOT NULL")
                .ToDictionary(b => b.Id, b => b.Citekey);
        }

        public List<Book> GetBooks(int authorId)
        {
            return Query(Builder().Join<Book, Author>((l, r) => l.AuthorMetadataId == r.AuthorMetadataId).Where<Author>(a => a.Id == authorId));
        }

        public List<Book> GetLinkedBooks(int authorId)
        {
            return Query(Builder().Where(WorkAuthorRepository.LinkedTo(authorId)));
        }

        public Dictionary<int, Book> GetLastBooks(IEnumerable<int> authorMetadataIds)
        {
            return GetClosestBooks(authorMetadataIds, "<", "DESC");
        }

        public Dictionary<int, Book> GetNextBooks(IEnumerable<int> authorMetadataIds)
        {
            return GetClosestBooks(authorMetadataIds, ">", "ASC");
        }

        // Each researcher's work with the release date closest to now, by AuthorMetadataId
        private Dictionary<int, Book> GetClosestBooks(IEnumerable<int> authorMetadataIds, string comparison, string order)
        {
            var ids = string.Join(",", authorMetadataIds);

            if (ids.Length == 0)
            {
                return new Dictionary<int, Book>();
            }

            var sql = $@"SELECT ""AuthorMetadataId"", ""BookId"" FROM (
                SELECT ""Links"".""AuthorMetadataId"", ""Links"".""BookId"",
                       ROW_NUMBER() OVER (PARTITION BY ""Links"".""AuthorMetadataId"" ORDER BY ""Books"".""ReleaseDate"" {order}, ""Books"".""Id"") AS ""Place""
                FROM ({WorkAuthorRepository.LinksSql}) ""Links""
                JOIN ""Books"" ON ""Books"".""Id"" = ""Links"".""BookId""
                WHERE ""Links"".""AuthorMetadataId"" IN ({ids}) AND ""Books"".""ReleaseDate"" {comparison} @now) ""Ranked""
                WHERE ""Place"" = 1";

            using var conn = _database.OpenConnection();

            var closest = conn.Query<(int AuthorMetadataId, int BookId)>(sql, new { now = DateTime.UtcNow }).ToList();
            var books = Get(closest.Select(c => c.BookId).Distinct()).ToDictionary(b => b.Id);

            return closest.ToDictionary(c => c.AuthorMetadataId, c => books[c.BookId]);
        }

        public List<Book> GetBooksByAuthorMetadataId(int authorMetadataId)
        {
            return Query(s => s.AuthorMetadataId == authorMetadataId);
        }

        public List<Book> GetBooksForRefresh(int authorMetadataId, List<string> foreignIds)
        {
            return Query(a => a.AuthorMetadataId == authorMetadataId || foreignIds.Contains(a.ForeignBookId));
        }

        public List<Book> GetBooksByFileIds(IEnumerable<int> fileIds)
        {
            return Query(new SqlBuilder(_database.DatabaseType)
                         .Join<Book, Edition>((b, e) => b.Id == e.BookId)
                         .Join<Edition, BookFile>((l, r) => l.Id == r.EditionId)
                         .Where<BookFile>(f => fileIds.Contains(f.Id)))
                .DistinctBy(x => x.Id)
                .ToList();
        }

        public Book FindById(string foreignBookId)
        {
            return Query(s => s.ForeignBookId == foreignBookId).SingleOrDefault();
        }

        public Book FindBySlug(string titleSlug)
        {
            return Query(s => s.TitleSlug == titleSlug).SingleOrDefault();
        }

        //x.Id == null is converted to SQL, so warning incorrect
#pragma warning disable CS0472
        private SqlBuilder BooksWithoutFilesBuilder(DateTime currentTime) => Builder()
            .Join<Book, Author>((l, r) => l.AuthorMetadataId == r.AuthorMetadataId)
            .Join<Author, AuthorMetadata>((l, r) => l.AuthorMetadataId == r.Id)
            .Join<Book, Edition>((b, e) => b.Id == e.BookId)
            .LeftJoin<Edition, BookFile>((t, f) => t.Id == f.EditionId)
            .Where<BookFile>(f => f.Id == null)
            .Where<Edition>(e => e.Monitored == true)
            .Where<Book>(a => a.ReleaseDate <= currentTime);
#pragma warning restore CS0472

        public PagingSpec<Book> BooksWithoutFiles(PagingSpec<Book> pagingSpec)
        {
            var currentTime = DateTime.UtcNow;

            pagingSpec.Records = GetPagedRecords(BooksWithoutFilesBuilder(currentTime), pagingSpec, PagedQuery);
            pagingSpec.TotalRecords = GetPagedRecordCount(BooksWithoutFilesBuilder(currentTime).SelectCountDistinct<Book>(x => x.Id), pagingSpec);

            return pagingSpec;
        }

        private SqlBuilder BooksWhereCutoffUnmetBuilder(List<QualitiesBelowCutoff> qualitiesBelowCutoff) => Builder()
            .Join<Book, Author>((l, r) => l.AuthorMetadataId == r.AuthorMetadataId)
            .Join<Author, AuthorMetadata>((l, r) => l.AuthorMetadataId == r.Id)
            .Join<Book, Edition>((b, e) => b.Id == e.BookId)
            .LeftJoin<Edition, BookFile>((t, f) => t.Id == f.EditionId)
            .Where<Edition>(e => e.Monitored == true)
            .Where(BuildQualityCutoffWhereClause(qualitiesBelowCutoff));

        private string BuildQualityCutoffWhereClause(List<QualitiesBelowCutoff> qualitiesBelowCutoff)
        {
            var clauses = new List<string>();

            foreach (var profile in qualitiesBelowCutoff)
            {
                foreach (var belowCutoff in profile.QualityIds)
                {
                    clauses.Add(string.Format("(\"Authors\".\"QualityProfileId\" = {0} AND \"BookFiles\".\"Quality\" LIKE '%_quality_: {1},%')", profile.ProfileId, belowCutoff));
                }
            }

            return string.Format("({0})", string.Join(" OR ", clauses));
        }

        public PagingSpec<Book> BooksWhereCutoffUnmet(PagingSpec<Book> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff)
        {
            pagingSpec.Records = GetPagedRecords(BooksWhereCutoffUnmetBuilder(qualitiesBelowCutoff), pagingSpec, PagedQuery);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(Book))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(BooksWhereCutoffUnmetBuilder(qualitiesBelowCutoff).Select(typeof(Book)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        public List<Book> BooksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var builder = Builder().Where<Book>(rg => rg.ReleaseDate >= startDate && rg.ReleaseDate <= endDate);

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder);
        }

        // Leaves out works that were over a year old when found. They come with a new researcher or a
        // correction at OpenAlex, hundreds at a time (#104).
        public List<Book> BooksFoundBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var oldest = startDate.AddYears(-1);
            var builder = Builder().Where<Book>(b => b.Added >= startDate && b.Added <= endDate && b.ReleaseDate >= oldest);

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder).Where(b => b.ReleaseDate >= b.Added.AddYears(-1)).ToList();
        }

        public List<Book> BooksWithArxivVersionBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var builder = Builder().Where(@"""Books"".""Id"" IN (SELECT ""Editions"".""BookId"" FROM ""Editions""
                WHERE ""Editions"".""ArxivVersion"" IS NOT NULL AND ""Editions"".""ReleaseDate"" >= @VersionsFrom AND ""Editions"".""ReleaseDate"" <= @VersionsTo)",
                new { VersionsFrom = startDate, VersionsTo = endDate });

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder);
        }

        public List<Book> AuthorBooksBetweenDates(Author author, DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var builder = Builder().Where<Book>(rg => rg.ReleaseDate >= startDate &&
                                                 rg.ReleaseDate <= endDate &&
                                                 rg.AuthorMetadataId == author.AuthorMetadataId);

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder);
        }

        public void SetMonitoredFlat(Book book, bool monitored)
        {
            book.Monitored = monitored;
            SetFields(book, p => p.Monitored);

            ModelUpdated(book, true);
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var books = ids.Select(x => new Book { Id = x, Monitored = monitored }).ToList();
            SetFields(books, p => p.Monitored);
        }

        public Book FindByTitle(int authorMetadataId, string title)
        {
            var cleanTitle = Parser.Parser.CleanAuthorName(title);

            if (string.IsNullOrEmpty(cleanTitle))
            {
                cleanTitle = title;
            }

            return Query(s => (s.CleanTitle == cleanTitle || s.Title == title) && s.AuthorMetadataId == authorMetadataId)
                .ExclusiveOrDefault();
        }

        public List<Book> GetAuthorBooksWithFiles(Author author)
        {
            return Query(Builder()
                         .Join<Book, Edition>((b, e) => b.Id == e.BookId)
                         .Join<Edition, BookFile>((t, f) => t.Id == f.EditionId)
                         .Where<Book>(x => x.AuthorMetadataId == author.AuthorMetadataId)
                         .Where<Edition>(e => e.Monitored == true));
        }

        public List<Book> GetLinkedBooksWithFiles(int authorId)
        {
            return Query(Builder()
                         .Join<Book, Edition>((b, e) => b.Id == e.BookId)
                         .Join<Edition, BookFile>((t, f) => t.Id == f.EditionId)
                         .Where(WorkAuthorRepository.LinkedTo(authorId))
                         .Where<Edition>(e => e.Monitored == true));
        }

        public List<int> WithMonitoredAuthor(IEnumerable<int> bookIds)
        {
            var ids = string.Join(",", bookIds);

            if (ids.Length == 0)
            {
                return new List<int>();
            }

            using var conn = _database.OpenConnection();

            return conn.Query<int>($"SELECT \"Id\" FROM \"Books\" WHERE \"Id\" IN ({ids}) AND \"Id\" IN ({WorkAuthorRepository.MonitoredSql})").ToList();
        }
    }
}
