using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MetadataSource.Merge;
using Scholarr.Core.Parser;

namespace Scholarr.Core.MetadataSource.OpenAlex
{
    // Scholarr's metadata provider. Without an OpenAlex key it makes no requests: searches return
    // nothing and lookups throw MetadataProviderException, which refresh treats as a temporary
    // failure, so nothing in the library is deleted.
    public class OpenAlexProvider : IProvideAuthorInfo, IProvideBookInfo, ISearchForNewAuthor, ISearchForNewBook, ISearchForNewEntity
    {
        public const string NotConfiguredMessage = "No OpenAlex API key is configured";

        // A researcher's works are fetched 200 a page; stop here so very prolific people
        // do not use up the daily budget. The most recent works come first.
        public const int MaxWorksPerResearcher = 2000;

        private static readonly Regex OrcidRegex = new (@"^(?:https?://orcid\.org/|orcid:)?(\d{4}-\d{4}-\d{4}-\d{3}[\dX])$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex AuthorIdRegex = new (@"^(?:https://openalex\.org/|openalex:)?(A\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex DoiRegex = new (@"^(?:https?://(?:dx\.)?doi\.org/|doi:)?(10\.\d{4,9}/\S+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex WorkIdRegex = new (@"^(?:https://openalex\.org/|openalex:)?(W\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IOpenAlexProxy _proxy;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IAuthorService _authorService;
        private readonly IMetadataMergeService _mergeService;
        private readonly IMergedWorks _mergedWorks;
        private readonly Logger _logger;

        public OpenAlexProvider(IOpenAlexProxy proxy, IConfigFileProvider configFileProvider, IAuthorService authorService, IMetadataMergeService mergeService, IMergedWorks mergedWorks, Logger logger)
        {
            _proxy = proxy;
            _configFileProvider = configFileProvider;
            _authorService = authorService;
            _mergeService = mergeService;
            _mergedWorks = mergedWorks;
            _logger = logger;
        }

        private bool Configured => _configFileProvider.OpenAlexApiKey.IsNotNullOrWhiteSpace();

        public Author GetAuthorInfo(string scholarrId, bool useCache = true)
        {
            EnsureConfigured();

            var resource = _proxy.GetAuthor(scholarrId) ?? throw new AuthorNotFoundException(scholarrId);
            var works = new List<WorkResource>();
            var cursor = "*";

            while (cursor != null && works.Count < MaxWorksPerResearcher)
            {
                var page = _proxy.GetWorksByAuthor(resource.Id, cursor);
                works.AddRange(page.Results ?? new List<WorkResource>());
                cursor = page.Results?.Count > 0 ? page.Meta?.NextCursor : null;
            }

            if (works.Count >= MaxWorksPerResearcher)
            {
                _logger.Info("{0} has more than {1} works; keeping the first {1}", resource.DisplayName, MaxWorksPerResearcher);
            }

            var author = OpenAlexMapper.MapAuthor(resource, works.Take(MaxWorksPerResearcher));
            _mergedWorks.Apply(author.Books.Value, FetchBook);
            _mergeService.ApplySaved(author.Books.Value);

            return author;
        }

        // OpenAlex has no change feed. Null (not an empty set) tells the scheduled refresh to
        // decide per researcher whether a refresh is due.
        public HashSet<string> GetChangedAuthors(DateTime startTime)
        {
            return null;
        }

        // Item1 is the researcher the work belongs to: the first of its authors already in the
        // library, otherwise its first author
        public Tuple<string, Book, List<AuthorMetadata>> GetBookInfo(string id)
        {
            EnsureConfigured();

            var work = _proxy.GetWork(id) ?? throw new BookNotFoundException(id);
            var authors = Authors(work);

            if (!authors.Any())
            {
                throw new BookNotFoundException(id, "OpenAlex lists no authors for work {0}", id);
            }

            var owner = Owner(authors);
            var book = OpenAlexMapper.MapBook(work);
            book.AuthorMetadata = owner;
            _mergedWorks.Apply(new List<Book> { book }, FetchBook);
            _mergeService.ApplySaved(new[] { book });

            return Tuple.Create(owner.ForeignAuthorId, book, authors);
        }

        public List<Author> SearchForNewAuthor(string title)
        {
            if (!Configured || title.IsNullOrWhiteSpace())
            {
                return new List<Author>();
            }

            var term = title.Trim();
            var orcid = OrcidRegex.Match(term);
            var authorId = AuthorIdRegex.Match(term);

            var found = orcid.Success ? Single(_proxy.GetAuthor("orcid:" + orcid.Groups[1].Value.ToUpperInvariant()))
                : authorId.Success ? Single(_proxy.GetAuthor(authorId.Groups[1].Value.ToUpperInvariant()))
                : _proxy.SearchAuthors(term);

            return found.Select(a => OpenAlexMapper.MapAuthor(a, null)).ToList();
        }

        public List<Book> SearchForNewBook(string title, string author, bool getAllEditions = true)
        {
            if (!Configured || title.IsNullOrWhiteSpace())
            {
                return new List<Book>();
            }

            var term = title.Trim();
            var doi = DoiRegex.Match(term);
            var workId = WorkIdRegex.Match(term);

            var found = doi.Success ? Single(_proxy.GetWork("doi:" + doi.Groups[1].Value.ToLowerInvariant()))
                : workId.Success ? Single(_proxy.GetWork(workId.Groups[1].Value.ToUpperInvariant()))
                : _proxy.SearchWorks(author.IsNotNullOrWhiteSpace() ? $"{term} {author.Trim()}" : term);

            return found.Select(PublishedWork).DistinctBy(w => w.Id).Select(MapSearchResult).Where(b => b != null).ToList();
        }

        public List<Book> SearchByIsbn(string isbn)
        {
            return new List<Book>();
        }

        public List<Book> SearchByAsin(string asin)
        {
            return new List<Book>();
        }

        // Used to match files tagged with a DOI or OpenAlex ID; anything else finds nothing
        public List<Book> SearchByDoi(string doi)
        {
            return doi.IsNotNullOrWhiteSpace() && DoiRegex.IsMatch(doi.Trim()) ? SearchForNewBook(doi, null) : new List<Book>();
        }

        public List<Book> SearchByOpenAlexId(string workId)
        {
            return workId.IsNotNullOrWhiteSpace() && WorkIdRegex.IsMatch(workId.Trim()) ? SearchForNewBook(workId, null) : new List<Book>();
        }

        // An ORCID or researcher ID finds a researcher, a DOI or work ID finds a work,
        // anything else searches both
        public List<object> SearchForNewEntity(string title)
        {
            if (!Configured || title.IsNullOrWhiteSpace())
            {
                return new List<object>();
            }

            var term = title.Trim();

            if (OrcidRegex.IsMatch(term) || AuthorIdRegex.IsMatch(term))
            {
                return SearchForNewAuthor(term).Cast<object>().ToList();
            }

            if (DoiRegex.IsMatch(term) || WorkIdRegex.IsMatch(term))
            {
                return SearchForNewBook(term, null).Cast<object>().ToList();
            }

            return SearchForNewAuthor(term).Cast<object>().Concat(SearchForNewBook(term, null)).ToList();
        }

        private Book FetchBook(string id)
        {
            var work = _proxy.GetWork(id);

            return work == null ? null : OpenAlexMapper.MapBook(work);
        }

        // A preprint merged into its published paper is found as that paper (#100)
        private WorkResource PublishedWork(WorkResource work)
        {
            var published = _mergedWorks.PublishedWork(OpenAlexProxy.ShortId(work.Id));

            return published == null ? work : _proxy.GetWork(published.ForeignBookId) ?? work;
        }

        private void EnsureConfigured()
        {
            if (!Configured)
            {
                throw new MetadataProviderException(NotConfiguredMessage);
            }
        }

        private static List<T> Single<T>(T item)
        {
            return item == null ? new List<T>() : new List<T> { item };
        }

        private static List<AuthorMetadata> Authors(WorkResource work)
        {
            return (work.Authorships ?? new List<AuthorshipResource>())
                .Where(a => a.Author?.Id != null)
                .Select(a => OpenAlexMapper.MapAuthorMetadata(new AuthorResource { Id = a.Author.Id, DisplayName = a.Author.DisplayName, Orcid = a.Author.Orcid }))
                .ToList();
        }

        // The researcher a work is filed under: the first of its authors already in the library,
        // otherwise its first author
        private AuthorMetadata Owner(List<AuthorMetadata> authors)
        {
            return authors.FirstOrDefault(a => _authorService.FindById(a.ForeignAuthorId) != null) ?? authors.FirstOrDefault();
        }

        // Search results show the work under the researcher it would be filed under, so adding one
        // can save it as it is; works without authors are left out
        private Book MapSearchResult(WorkResource work)
        {
            var metadata = Owner(Authors(work));

            if (metadata == null)
            {
                return null;
            }

            var book = OpenAlexMapper.MapBook(work);
            book.AuthorMetadata = metadata;
            book.Author = new Author { Metadata = metadata, CleanName = metadata.Name.CleanAuthorName() };

            return book;
        }
    }
}
