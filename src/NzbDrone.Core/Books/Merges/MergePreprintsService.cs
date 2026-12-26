using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books.Commands;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;

namespace NzbDrone.Core.Books
{
    // OpenAlex sometimes lists a preprint and its published paper as two works. The preprint is
    // merged into the paper, so it can be upgraded and shows once (#100).
    public class MergePreprintsService : IExecute<MergePreprintsCommand>, IHandle<AuthorRefreshCompleteEvent>
    {
        private readonly IWorkMergeRepository _repository;
        private readonly IBookService _bookService;
        private readonly IEditionService _editionService;
        private readonly IAuthorService _authorService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDeleteMediaFiles _mediaFileDeletionService;
        private readonly IRenameBookFileService _renameBookFileService;
        private readonly IHistoryService _historyService;
        private readonly IQueueService _queueService;
        private readonly IConfigService _configService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public MergePreprintsService(IWorkMergeRepository repository,
                                     IBookService bookService,
                                     IEditionService editionService,
                                     IAuthorService authorService,
                                     IMediaFileService mediaFileService,
                                     IDeleteMediaFiles mediaFileDeletionService,
                                     IRenameBookFileService renameBookFileService,
                                     IHistoryService historyService,
                                     IQueueService queueService,
                                     IConfigService configService,
                                     IManageCommandQueue commandQueueManager,
                                     IEventAggregator eventAggregator,
                                     Logger logger)
        {
            _repository = repository;
            _bookService = bookService;
            _editionService = editionService;
            _authorService = authorService;
            _mediaFileService = mediaFileService;
            _mediaFileDeletionService = mediaFileDeletionService;
            _renameBookFileService = renameBookFileService;
            _historyService = historyService;
            _queueService = queueService;
            _configService = configService;
            _commandQueueManager = commandQueueManager;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Handle(AuthorRefreshCompleteEvent message)
        {
            // Low: while it waits for running tasks to finish, others may still start before it
            _commandQueueManager.Push(new MergePreprintsCommand(), CommandPriority.Low);
        }

        public void Execute(MergePreprintsCommand message)
        {
            var works = PreprintMatcher.Possible(_bookService.GetAllBooks());

            if (!works.Any())
            {
                return;
            }

            _bookService.LoadWorkAuthors(works);
            var copies = _editionService.GetEditionsByBook(works.Select(w => w.Id)).ToLookup(e => e.BookId);
            var split = _repository.All().Where(m => m.Split).Select(m => (m.ForeignBookId, m.MergedInto)).ToHashSet();
            var downloading = _queueService.GetQueue()
                .SelectMany(q => (q.RemoteBook?.Books ?? new List<Book>()).Append(q.Book))
                .Where(b => b != null)
                .Select(b => b.Id)
                .ToHashSet();

            foreach (var (preprint, published) in PreprintMatcher.Find(works, copies))
            {
                if (split.Contains((preprint.ForeignBookId, published.ForeignBookId)) || !preprint.AnyEditionOk || !published.AnyEditionOk)
                {
                    continue;
                }

                if (downloading.Contains(preprint.Id) || downloading.Contains(published.Id))
                {
                    _logger.Debug("Not merging {0} into {1} yet, because one of them is downloading", preprint, published);
                    continue;
                }

                try
                {
                    Merge(preprint, published);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Couldn't merge the preprint {0} into {1}", preprint, published);
                }
            }
        }

        private void Merge(Book preprint, Book published)
        {
            var from = _authorService.GetAuthorByMetadataId(preprint.AuthorMetadataId);
            var home = _authorService.GetAuthorByMetadataId(published.AuthorMetadataId);
            var files = _mediaFileService.GetFilesByBook(preprint.Id);
            var publishedFiles = _mediaFileService.GetFilesByBook(published.Id);

            // First, so that a merge that is interrupted is finished by the next one
            SaveRecord(preprint, published, from, files);

            files = files.Except(RecycleReplaced(from, files, publishedFiles)).ToList();

            MoveCopies(preprint, published, files);

            if (files.Any() && !publishedFiles.Any())
            {
                // As after an import: the version shown is the one the file is
                _editionService.SetMonitored(_editionService.GetEdition(files.First().EditionId));
            }

            var history = _historyService.GetByBook(preprint.Id, null);
            history.ForEach(h =>
            {
                h.BookId = published.Id;
                h.AuthorId = home.Id;
            });
            _historyService.UpdateMany(history);
            _repository.MoveExtraFiles(preprint.Id, published.Id);

            published.Monitored |= preprint.Monitored;
            published.ArxivId = published.ArxivId.IsNotNullOrWhiteSpace() ? published.ArxivId : preprint.ArxivId;

            if (preprint.AddOptions?.AddType == BookAddType.Manual)
            {
                published.AddOptions.AddType = BookAddType.Manual;
            }

            _bookService.UpdateMany(new List<Book> { published });
            _bookService.DeleteMany(new List<Book> { preprint });

            if (files.Any() && from.Id != home.Id)
            {
                // A file that can't be moved stays where it is and keeps its work
                files.ForEach(f => f.Author = home);
                _renameBookFileService.RenameFiles(files, home);
            }

            _logger.Info("Merged the preprint {0} into its published paper {1}", preprint, published);

            var merged = _bookService.GetBook(published.Id);
            _eventAggregator.PublishEvent(new BookEditedEvent(merged, merged));
        }

        private void SaveRecord(Book preprint, Book published, Author from, List<BookFile> files)
        {
            var earlier = _repository.FindFor(new[] { preprint.ForeignBookId }).FirstOrDefault(m => m.ForeignBookId == preprint.ForeignBookId);

            _repository.Upsert(new WorkMerge
            {
                Id = earlier?.Id ?? 0,
                ForeignBookId = preprint.ForeignBookId,
                MergedInto = published.ForeignBookId,
                Merged = DateTime.UtcNow,
                Title = preprint.Title,
                ReleaseDate = preprint.ReleaseDate,
                Citekey = preprint.Citekey,
                ForeignAuthorId = from.ForeignAuthorId,
                Monitored = preprint.Monitored,
                MergedIntoMonitored = published.Monitored,
                FileIds = files.Select(f => f.Id).ToList(),
                HistoryIds = _historyService.GetByBook(preprint.Id, null).Select(h => h.Id).ToList()
            });
        }

        // A preprint's file is replaced by a better one, as in an upgrade, but only when a recycle bin
        // keeps it. Nobody asked for this merge, so it must not delete anything for good.
        private List<BookFile> RecycleReplaced(Author author, List<BookFile> files, List<BookFile> publishedFiles)
        {
            var better = publishedFiles.Any(f => f.Quality.Quality == Quality.PublishedPDF || f.Quality.Quality == Quality.AcceptedPDF);

            if (!better || _configService.RecycleBin.IsNullOrWhiteSpace())
            {
                return new List<BookFile>();
            }

            var replaced = files.Where(f => f.Quality.Quality == Quality.PreprintPDF).ToList();
            replaced.ForEach(f => _mediaFileDeletionService.DeleteTrackFile(author, f));

            return replaced;
        }

        // The preprint's copies go to the paper, except those it has already. Those are deleted with
        // the preprint, after their files have moved to the paper's own copy.
        private void MoveCopies(Book preprint, Book published, List<BookFile> files)
        {
            var own = _editionService.GetEditionsByBook(published.Id);
            var moved = new List<Edition>();

            foreach (var copy in _editionService.GetEditionsByBook(preprint.Id))
            {
                var same = MergedWorksService.SameCopy(copy, own);

                if (same == null)
                {
                    copy.BookId = published.Id;
                    copy.Monitored = false;
                    moved.Add(copy);
                    continue;
                }

                var filesOfCopy = files.Where(f => f.EditionId == copy.Id).ToList();
                filesOfCopy.ForEach(f => f.EditionId = same.Id);
                _mediaFileService.Update(filesOfCopy);
            }

            _editionService.UpdateMany(moved);
        }
    }
}
