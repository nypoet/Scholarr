using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource.Arxiv;

namespace NzbDrone.Core.MetadataSource.Merge
{
    // After a researcher's refresh, asks arXiv about their works that have an arXiv ID and no recent
    // saved answer, up to 100 per request, saves the answers and merges them (MetadataMerger). An
    // answer is asked again after 180 days, and an ID arXiv did not know after 30.
    public class ArxivFillInService : IExecute<FillInFromArxivCommand>, IHandle<AuthorRefreshCompleteEvent>
    {
        public static readonly TimeSpan RecheckFound = TimeSpan.FromDays(180);
        public static readonly TimeSpan RecheckNotFound = TimeSpan.FromDays(30);

        private readonly IBookService _bookService;
        private readonly IEditionService _editionService;
        private readonly IProviderRecordRepository _repository;
        private readonly IArxivProxy _arxiv;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public ArxivFillInService(IBookService bookService,
                                  IEditionService editionService,
                                  IProviderRecordRepository repository,
                                  IArxivProxy arxiv,
                                  IManageCommandQueue commandQueueManager,
                                  Logger logger)
        {
            _bookService = bookService;
            _editionService = editionService;
            _repository = repository;
            _arxiv = arxiv;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public void Handle(AuthorRefreshCompleteEvent message)
        {
            _commandQueueManager.Push(new FillInFromArxivCommand(message.Author.Id));
        }

        public void Execute(FillInFromArxivCommand message)
        {
            var books = _bookService.GetBooksByAuthor(message.AuthorId);
            var editions = _editionService.GetEditionsByBook(books.Select(b => b.Id)).ToLookup(e => e.BookId);

            var works = books
                .Select(b => (Book: b, Edition: MetadataMerger.MainEdition(editions[b.Id]), Id: MetadataMerger.ArxivId(b)))
                .Where(x => x.Id != null)
                .ToList();

            var saved = _repository.Find(MetadataMerger.Arxiv, works.Select(x => x.Id)).ToDictionary(r => r.Identifier);
            var due = works.Where(x => !saved.TryGetValue(x.Id, out var record) || IsStale(record)).ToList();

            if (!due.Any())
            {
                return;
            }

            var changedBooks = new List<Book>();
            var changedEditions = new List<Edition>();

            foreach (var batch in due.Chunk(ArxivProxy.MaxIdsPerCall))
            {
                List<ArxivEntry> entries;

                try
                {
                    entries = _arxiv.GetEntries(batch.Select(x => x.Id));
                }
                catch (Exception ex) when (ex is MetadataProviderException || ex is HttpException)
                {
                    // Paused after refusals, or unreachable: try again after the next refresh
                    _logger.Warn("Stopped filling in works from arXiv: {0}", ex.Message);
                    break;
                }

                var found = entries.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());

                foreach (var (book, edition, id) in batch)
                {
                    var record = saved.TryGetValue(id, out var existing) ? existing : new ProviderRecord { Provider = MetadataMerger.Arxiv, Identifier = id };
                    Update(record, found.TryGetValue(id, out var entry) ? entry : null);
                    _repository.Upsert(record);
                    saved[id] = record;

                    if (MetadataMerger.Merge(book, edition, record) && !changedBooks.Contains(book))
                    {
                        changedBooks.Add(book);
                        changedEditions.Add(edition);
                    }
                }
            }

            _bookService.UpdateMany(changedBooks);
            _editionService.UpdateMany(changedEditions.Where(e => e != null).ToList());

            _logger.Info("Asked arXiv about {0} works; filled in {1}", due.Count, changedBooks.Count);
        }

        public static bool IsStale(ProviderRecord record)
        {
            return record.Checked < DateTime.UtcNow - (record.Found ? RecheckFound : RecheckNotFound);
        }

        private static void Update(ProviderRecord record, ArxivEntry entry)
        {
            record.Checked = DateTime.UtcNow;
            record.Found = entry != null;
            record.ReleaseDate = entry?.Published;
            record.Overview = entry?.Summary;
            record.Comment = entry?.Comment;

            // An arXiv copy does not make the work a preprint hosted by arXiv: the published
            // version may be elsewhere, so type and publisher are left to OpenAlex
            record.WorkType = null;
            record.Publisher = null;
            record.PageCount = 0;
        }
    }
}
