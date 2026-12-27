using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource;

namespace Scholarr.Core.Books
{
    public interface IHandOverSharedWorks
    {
        void HandOverUncredited(Author home, List<Book> credited);
        void MoveTo(int workId, int authorId);
    }

    // When a shared work's home researcher goes, the work goes to the library researcher among its
    // other authors who was added first (#93). The user can also choose the home (#91).
    public class HandOverSharedWorksService : IHandOverSharedWorks,
                                              IHandle<AuthorDeletingEvent>,
                                              IExecute<MoveWorksCommand>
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

        // The user's choice, so all or nothing: when a file can't be moved the work goes back
        public void MoveTo(int workId, int authorId)
        {
            var works = _bookService.GetBooks(new[] { workId });
            var work = works.Single();
            var from = _authorService.GetAuthorByMetadataId(work.AuthorMetadataId);

            if (from.Id == authorId)
            {
                return;
            }

            var to = _authorService.GetAuthor(authorId);
            _bookService.LoadWorkAuthors(works);

            if (work.WorkAuthors.Value.All(w => w.ForeignAuthorId != to.ForeignAuthorId))
            {
                throw Refused($"{to.Name} is not an author of this work", authorId);
            }

            _logger.Info("Moving {0} from {1} to {2}", work, from.Name, to.Name);

            var files = _mediaFileService.GetFilesByBook(workId);
            SetHome(from, to, works, files);

            var moved = files.Where(f => to.Path.IsParentPath(f.Path)).ToList();

            if (moved.Count < files.Count)
            {
                _logger.Warn("Moving {0} back to {1}, because not all of its files could be moved", work, from.Name);
                SetHome(to, from, works, moved);

                throw Refused($"The file could not be moved to {to.Path}, so nothing was changed. A file with the same name may already be there; the log has the reason.", authorId);
            }
        }

        // Many works at once (#95). One that can't move stays where it is, and the rest carry on.
        public void Execute(MoveWorksCommand message)
        {
            var to = _authorService.GetAuthor(message.AuthorId);
            var works = _bookService.GetBooks(message.BookIds);
            var stayed = 0;

            for (var i = 0; i < works.Count; i++)
            {
                _logger.ProgressInfo("Moving work {0} of {1} to {2}", i + 1, works.Count, to.Name);

                try
                {
                    MoveTo(works[i].Id, to.Id);
                }
                catch (ValidationException ex)
                {
                    stayed++;
                    _logger.Warn("{0} stays where it is: {1}", works[i], string.Join("; ", ex.Errors.Select(e => e.ErrorMessage)));
                }
                catch (Exception ex)
                {
                    stayed++;
                    _logger.Error(ex, "Couldn't move {0} to {1}", works[i], to.Name);
                }
            }

            var moved = works.Count - stayed;
            var result = $"Moved {moved} {(moved == 1 ? "work" : "works")} to {to.Name}";

            _logger.ProgressInfo("{0}", stayed == 0 ? result : $"{result}; {stayed} stayed, see the log");
        }

        private static ValidationException Refused(string message, int authorId)
        {
            return new ValidationException(new List<ValidationFailure> { new ValidationFailure("AuthorId", message, authorId) });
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

            var files = works.SelectMany(b => _mediaFileService.GetFilesByBook(b.Id)).ToList();

            // While the work is still with its old home, which the file's folder belongs to
            if (deleteFiles)
            {
                files.ForEach(f => DeleteFile(from, f));
                files.Clear();
            }

            // A file that can't be moved stays where it is and keeps its work
            SetHome(from, to, works, files);
        }

        private void SetHome(Author from, Author to, List<Book> works, List<BookFile> files)
        {
            _bookService.SetAuthor(works, to);
            _eventAggregator.PublishEvent(new BooksHandedOverEvent(works, from, to));

            if (files.Any())
            {
                // Loaded with the old home; the rename is recorded under the new one
                files.ForEach(f => f.Author = to);
                _renameBookFileService.RenameFiles(files, to);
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
