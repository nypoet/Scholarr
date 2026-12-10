using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Books;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Indexers.OpenAccess
{
    // Offers the open copies Scholarr already knows about (arXiv, and publisher and repository
    // copies from OpenAlex) as Direct releases (#64). It reads only the local database and never
    // calls a provider, so searches never wait on one. Only copies marked open with a direct PDF
    // link are offered; the Direct download client fetches them through the safe downloader.
    public class OpenAccess : IndexerBase<OpenAccessSettings>
    {
        // RSS sync offers at most this many copies, for the newest wanted works first
        public const int RssLimit = 100;

        private readonly IBookService _bookService;
        private readonly IBookCutoffService _bookCutoffService;
        private readonly IEditionService _editionService;
        private readonly IAuthorService _authorService;

        public OpenAccess(IBookService bookService,
                          IBookCutoffService bookCutoffService,
                          IEditionService editionService,
                          IAuthorService authorService,
                          IIndexerStatusService indexerStatusService,
                          IConfigService configService,
                          IParsingService parsingService,
                          Logger logger)
            : base(indexerStatusService, configService, parsingService, logger)
        {
            _bookService = bookService;
            _bookCutoffService = bookCutoffService;
            _editionService = editionService;
            _authorService = authorService;
        }

        public override string Name => "Open Access";
        public override DownloadProtocol Protocol => DownloadProtocol.Direct;
        public override bool SupportsRss => true;
        public override bool SupportsSearch => true;

        public override Task<IList<ReleaseInfo>> FetchRecent()
        {
            // Monitored works with no file, then those below the cutoff, newest first
            var wanted = Wanted(_bookService.BooksWithoutFiles)
                .Concat(Wanted(_bookCutoffService.BooksWhereCutoffUnmet))
                .DistinctBy(b => b.Id)
                .OrderByDescending(b => b.ReleaseDate ?? DateTime.MinValue)
                .ToList();

            var authors = new Dictionary<int, string>();
            var releases = ReleasesFor(wanted, b => AuthorName(authors, b)).Take(RssLimit);

            return Task.FromResult(CleanupReleases(releases));
        }

        public override Task<IList<ReleaseInfo>> Fetch(BookSearchCriteria searchCriteria)
        {
            return Task.FromResult(CleanupReleases(ReleasesFor(searchCriteria.Books, _ => searchCriteria.Author.Name)));
        }

        public override Task<IList<ReleaseInfo>> Fetch(AuthorSearchCriteria searchCriteria)
        {
            return Task.FromResult(CleanupReleases(ReleasesFor(searchCriteria.Books, _ => searchCriteria.Author.Name)));
        }

        public override HttpRequest GetDownloadRequest(string link)
        {
            return new HttpRequest(link);
        }

        protected override Task Test(List<ValidationFailure> failures)
        {
            return Task.CompletedTask;
        }

        private static IEnumerable<Book> Wanted(Func<PagingSpec<Book>, PagingSpec<Book>> query)
        {
            var spec = new PagingSpec<Book>
            {
                Page = 1,
                PageSize = RssLimit * 2,
                SortKey = "releaseDate",
                SortDirection = SortDirection.Descending
            };

            spec.FilterExpressions.Add(b => b.Monitored == true && b.Author.Value.Monitored == true);

            return query(spec).Records;
        }

        private string AuthorName(Dictionary<int, string> cache, Book book)
        {
            if (!cache.TryGetValue(book.AuthorMetadataId, out var name))
            {
                name = _authorService.GetAuthorByMetadataId(book.AuthorMetadataId)?.Name ?? string.Empty;
                cache[book.AuthorMetadataId] = name;
            }

            return name;
        }

        private IEnumerable<ReleaseInfo> ReleasesFor(List<Book> books, Func<Book, string> authorName)
        {
            if (books == null || !books.Any())
            {
                yield break;
            }

            var copies = _editionService.GetEditionsByBook(books.Select(b => b.Id))
                .Where(IsOffered)
                .ToLookup(e => e.BookId);

            foreach (var book in books)
            {
                // A work pinned to one copy (Edit work → Version) is only offered that copy (#64)
                foreach (var copy in copies[book.Id].Where(c => book.AnyEditionOk || c.Monitored))
                {
                    yield return ToRelease(authorName(book), book, copy);
                }
            }
        }

        public static bool IsOffered(Edition copy)
        {
            return copy.IsOpenAccess &&
                   Uri.TryCreate(copy.PdfUrl, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        public static DirectReleaseInfo ToRelease(string authorName, Book book, Edition copy)
        {
            var host = new Uri(copy.PdfUrl).Host;
            var date = copy.ReleaseDate ?? book.ReleaseDate ?? DateTime.UtcNow;

            return new DirectReleaseInfo
            {
                Guid = $"direct:{copy.ForeignEditionId}:{copy.PdfUrl}",
                Title = Title(authorName, book, copy, host, date),
                Author = authorName,
                Book = book.Title,
                ForeignBookId = book.ForeignBookId,
                DownloadUrl = copy.PdfUrl,
                InfoUrl = copy.Links?.FirstOrDefault()?.Url ?? copy.PdfUrl,
                PublishDate = date,
                Size = 0,
                Source = host,
                Origin = copy.Publisher
            };
        }

        // The title carries the version in words the quality parser reads (#52) and the host, so
        // a failed copy can be blocklisted without blocking the work's other copies
        public static string Title(string authorName, Book book, Edition copy, string host, DateTime date)
        {
            var arxivId = book.ArxivId.IsNotNullOrWhiteSpace() && copy.ForeignEditionId?.Contains(":arxiv:") == true ?
                book.ArxivId :
                null;

            var version = copy.VersionType switch
            {
                VersionType.Preprint when arxivId != null => $"arXiv {arxivId.Replace('/', '_')}v{copy.ArxivVersion ?? 1}",
                VersionType.Preprint => "Preprint",
                VersionType.Accepted => "Accepted Manuscript",
                VersionType.Published => "Published Version",
                _ => null
            };

            var label = version == null ? host : $"{version}, {host}";

            return $"{authorName} - {book.Title} ({date.Year}) [{label}] PDF";
        }
    }
}
