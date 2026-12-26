using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Books.Commands;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Books
{
    // Brings a preprint that was merged into its published paper back as a work of its own (#101),
    // from what MergePreprintsService saved. The refresh queued at the end fills in the rest.
    public class SplitWorkService : IExecute<SplitWorkCommand>
    {
        private readonly IWorkMergeRepository _repository;
        private readonly IBookService _bookService;
        private readonly IEditionService _editionService;
        private readonly IAuthorService _authorService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IRenameBookFileService _renameBookFileService;
        private readonly IHistoryService _historyService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public SplitWorkService(IWorkMergeRepository repository,
                                IBookService bookService,
                                IEditionService editionService,
                                IAuthorService authorService,
                                IMediaFileService mediaFileService,
                                IRenameBookFileService renameBookFileService,
                                IHistoryService historyService,
                                IManageCommandQueue commandQueueManager,
                                IEventAggregator eventAggregator,
                                Logger logger)
        {
            _repository = repository;
            _bookService = bookService;
            _editionService = editionService;
            _authorService = authorService;
            _mediaFileService = mediaFileService;
            _renameBookFileService = renameBookFileService;
            _historyService = historyService;
            _commandQueueManager = commandQueueManager;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Execute(SplitWorkCommand message)
        {
            var published = _bookService.GetBook(message.BookId);
            var merge = _repository.FindFor(new[] { published.ForeignBookId })
                .FirstOrDefault(m => m.ForeignBookId == message.ForeignBookId && m.MergedInto == published.ForeignBookId);

            if (merge == null)
            {
                _logger.Warn("{0} has no merged preprint {1} to split off", published, message.ForeignBookId);
                return;
            }

            // First: if anything below fails, the next refresh still brings the preprint back
            merge.Split = true;
            _repository.Update(merge);

            if (_bookService.FindById(merge.ForeignBookId) == null)
            {
                Split(merge, published);
            }

            _logger.ProgressInfo("Split off the preprint {0}", merge.Title);
        }

        private void Split(WorkMerge merge, Book published)
        {
            var publishedHome = _authorService.GetAuthorByMetadataId(published.AuthorMetadataId);
            var home = _authorService.FindById(merge.ForeignAuthorId) ?? publishedHome;
            var preprint = Restore(merge, published, home);

            _bookService.InsertMany(new List<Book> { preprint });

            var files = MoveCopiesAndFiles(merge, preprint, published);

            var history = _historyService.GetByBook(published.Id, null).Where(h => merge.HistoryIds.Contains(h.Id)).ToList();
            history.ForEach(h =>
            {
                h.BookId = preprint.Id;
                h.AuthorId = home.Id;
            });
            _historyService.UpdateMany(history);
            _repository.MoveExtraFilesOf(files.Select(f => f.Id), preprint.Id);

            // The arXiv number goes too when it came with the preprint
            if (!_editionService.GetEditionsByBook(published.Id).Any(c => MergedWorksService.IsArxivCopy(c, published.ArxivId)))
            {
                published.ArxivId = null;
            }

            published.Monitored = merge.MergedIntoMonitored;
            _bookService.UpdateMany(new List<Book> { published });

            if (files.Any() && home.Id != publishedHome.Id)
            {
                files.ForEach(f => f.Author = home);
                _renameBookFileService.RenameFiles(files, home);
            }

            foreach (var work in _bookService.GetBooks(new[] { published.Id, preprint.Id }))
            {
                _eventAggregator.PublishEvent(new BookEditedEvent(work, work));
            }

            _commandQueueManager.Push(new BulkRefreshBookCommand(new List<int> { published.Id, preprint.Id }));
        }

        private Book Restore(WorkMerge merge, Book published, Author home)
        {
            var authors = new List<Book> { published };
            _bookService.LoadWorkAuthors(authors);

            // Another work may have been given the key in the meantime; then the preprint gets a new one
            var isKeyFree = _bookService.GetAllBooks().All(b => !string.Equals(b.Citekey, merge.Citekey, StringComparison.OrdinalIgnoreCase));

            return new Book
            {
                ForeignBookId = merge.ForeignBookId,
                TitleSlug = merge.ForeignBookId,
                Title = merge.Title,
                CleanTitle = Parser.Parser.CleanAuthorName(merge.Title),
                ReleaseDate = merge.ReleaseDate,
                WorkType = "preprint",
                ArxivId = published.ArxivId,
                Citekey = isKeyFree ? merge.Citekey : null,
                Monitored = merge.Monitored,
                AnyEditionOk = true,
                Added = DateTime.UtcNow,
                Author = home,
                AuthorMetadataId = home.AuthorMetadataId,
                AddOptions = new AddBookOptions { AddType = published.AddOptions.AddType },
                WorkAuthors = published.WorkAuthors.Value
                    .Select(a => new WorkAuthor { Position = a.Position, Name = a.Name, ForeignAuthorId = a.ForeignAuthorId, Orcid = a.Orcid })
                    .ToList()
            };
        }

        // Returns the files that went back to the preprint
        private List<BookFile> MoveCopiesAndFiles(WorkMerge merge, Book preprint, Book published)
        {
            var copies = _editionService.GetEditionsByBook(published.Id);
            var back = copies.Where(c => c.ForeignEditionId == merge.ForeignBookId || c.ForeignEditionId.StartsWith(merge.ForeignBookId + ":")).ToList();
            var kept = copies.Except(back).ToList();
            var files = _mediaFileService.GetFilesByBook(published.Id)
                .Where(f => merge.FileIds.Contains(f.Id) || back.Any(c => c.Id == f.EditionId))
                .ToList();

            if (back.Any())
            {
                back.ForEach(c => c.BookId = preprint.Id);
                _editionService.UpdateMany(back);
            }
            else
            {
                // The paper had all of its copies already. The refresh replaces this one with the real ones.
                back.Add(new Edition
                {
                    BookId = preprint.Id,
                    ForeignEditionId = merge.ForeignBookId,
                    TitleSlug = merge.ForeignBookId,
                    Title = merge.Title,
                    ReleaseDate = merge.ReleaseDate,
                    VersionType = VersionType.Preprint
                });
                _editionService.InsertMany(back);
            }

            var astray = files.Where(f => back.All(c => c.Id != f.EditionId)).ToList();
            astray.ForEach(f => f.EditionId = back.First().Id);
            _mediaFileService.Update(astray);

            ShowOne(back, files);
            ShowOne(kept, _mediaFileService.GetFilesByBook(published.Id));

            return files;
        }

        // Each work shows exactly one version: the one its file is, else what it showed, else the best
        private void ShowOne(List<Edition> copies, List<BookFile> files)
        {
            if (!copies.Any())
            {
                return;
            }

            _editionService.SetMonitored(copies
                .OrderByDescending(c => files.Any(f => f.EditionId == c.Id))
                .ThenByDescending(c => c.Monitored)
                .ThenByDescending(c => c.VersionType)
                .ThenByDescending(c => c.IsOpenAccess)
                .First());
        }
    }
}
