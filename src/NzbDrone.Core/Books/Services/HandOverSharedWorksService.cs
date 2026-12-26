using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;

namespace NzbDrone.Core.Books
{
    public interface IHandOverSharedWorks
    {
        void HandOverUncredited(Author home, List<Book> credited);
    }

    // When a shared work's home researcher goes, the work goes to the library researcher among its
    // other authors who was added first (#93)
    public class HandOverSharedWorksService : IHandOverSharedWorks,
                                              IHandle<AuthorDeletingEvent>
    {
        private readonly IAuthorService _authorService;
        private readonly IBookService _bookService;
        private readonly IProvideBookInfo _bookInfo;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDeleteMediaFiles _mediaFileDeletionService;
        private readonly IRenameBookFileService _renameBookFileService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public HandOverSharedWorksService(IAuthorService authorService,
                                          IBookService bookService,
                                          IProvideBookInfo bookInfo,
                                          IMediaFileService mediaFileService,
                                          IDeleteMediaFiles mediaFileDeletionService,
                                          IRenameBookFileService renameBookFileService,
                                          IEventAggregator eventAggregator,
                                          Logger logger)
        {
            _authorService = authorService;
            _bookService = bookService;
            _bookInfo = bookInfo;
            _mediaFileService = mediaFileService;
            _mediaFileDeletionService = mediaFileDeletionService;
            _renameBookFileService = renameBookFileService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Handle(AuthorDeletingEvent message)
        {
            var works = _bookService.GetBooksByAuthor(message.Author.Id);
            _bookService.LoadWorkAuthors(works);

            HandOver(message.Author, works, message.DeleteFiles);
        }

        // credited are the works the provider lists for the home researcher now. One that is missing
        // is looked up by itself, because it may be missing for another reason. A failed lookup
        // stops the refresh, so nothing is removed on a guess.
        public void HandOverUncredited(Author home, List<Book> credited)
        {
            var ids = credited.Select(b => b.ForeignBookId).ToHashSet();
            var missing = _bookService.GetBooksByAuthor(home.Id).Where(b => !ids.Contains(b.ForeignBookId)).ToList();
            _bookService.LoadWorkAuthors(missing);

            var uncredited = new List<Book>();

            foreach (var work in missing.Where(b => b.WorkAuthors.Value.Any(w => w.AuthorId > 0 && w.AuthorId != home.Id)))
            {
                try
                {
                    var current = _bookInfo.GetBookInfo(work.ForeignBookId).Item2;

                    if (current.ForeignBookId == work.ForeignBookId &&
                        !current.WorkAuthorsTruncated &&
                        current.WorkAuthors.Value.All(w => w.ForeignAuthorId != home.ForeignAuthorId))
                    {
                        work.WorkAuthors = current.WorkAuthors;
                        work.WorkAuthorsTruncated = false;
                        uncredited.Add(work);
                    }
                }
                catch (BookNotFoundException)
                {
                    _logger.Debug("{0} is no longer known to the provider", work);
                }
            }

            HandOver(home, uncredited, false);
        }

        private void HandOver(Author from, List<Book> works, bool deleteFiles)
        {
            if (!works.Any())
            {
                return;
            }

            var others = _authorService.GetAllAuthors().Where(a => a.Id != from.Id).OrderBy(a => a.Added).ThenBy(a => a.Id).ToList();

            var groups = works
                .Select(b => (Book: b, To: others.FirstOrDefault(a => b.WorkAuthors.Value.Any(w => w.ForeignAuthorId == a.ForeignAuthorId))))
                .Where(x => x.To != null)
                .GroupBy(x => x.To, x => x.Book);

            foreach (var group in groups)
            {
                HandOver(from, group.Key, group.ToList(), deleteFiles);
            }
        }

        private void HandOver(Author from, Author to, List<Book> works, bool deleteFiles)
        {
            _logger.Info("Handing {0} shared works over from {1} to {2}", works.Count, from.Name, to.Name);

            // While the work is still with its old home, which the file's folder belongs to
            if (deleteFiles)
            {
                foreach (var file in works.SelectMany(b => _mediaFileService.GetFilesByBook(b.Id)))
                {
                    DeleteFile(from, file);
                }
            }

            _bookService.SetAuthor(works, to);
            _eventAggregator.PublishEvent(new BooksHandedOverEvent(works, from, to));

            if (!deleteFiles)
            {
                // A file that can't be moved stays where it is and keeps its work
                var files = works.SelectMany(b => _mediaFileService.GetFilesByBook(b.Id)).ToList();

                if (files.Any())
                {
                    _renameBookFileService.RenameFiles(files, to);
                }
            }

            foreach (var work in _bookService.GetBooks(works.Select(b => b.Id)))
            {
                _eventAggregator.PublishEvent(new BookEditedEvent(work, work));
            }
        }

        private void DeleteFile(Author author, BookFile file)
        {
            try
            {
                _mediaFileDeletionService.DeleteTrackFile(author, file);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't delete the file of a shared work: {0}", file.Path);
            }
        }
    }
}
