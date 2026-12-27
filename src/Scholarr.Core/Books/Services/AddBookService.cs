using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Exceptions;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Books
{
    public interface IAddBookService
    {
        Book AddBook(Book book, bool doRefresh = true);
        List<Book> AddBooks(List<Book> books, bool doRefresh = true);
    }

    public class AddBookService : IAddBookService
    {
        private readonly IAuthorService _authorService;
        private readonly IAddAuthorService _addAuthorService;
        private readonly IBookService _bookService;
        private readonly IProvideBookInfo _bookInfo;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly IMergedWorks _mergedWorks;
        private readonly Logger _logger;

        public AddBookService(IAuthorService authorService,
                               IAddAuthorService addAuthorService,
                               IBookService bookService,
                               IProvideBookInfo bookInfo,
                               IImportListExclusionService importListExclusionService,
                               IMergedWorks mergedWorks,
                               Logger logger)
        {
            _authorService = authorService;
            _addAuthorService = addAuthorService;
            _bookService = bookService;
            _bookInfo = bookInfo;
            _importListExclusionService = importListExclusionService;
            _mergedWorks = mergedWorks;
            _logger = logger;
        }

        public Book AddBook(Book book, bool doRefresh = true)
        {
            _logger.Debug($"Adding book {book}");

            // A preprint merged into its published paper is in the library already (#100)
            var published = _mergedWorks.PublishedWork(book.ForeignBookId);

            if (published != null)
            {
                _logger.Info("{0} is part of {1}, which is in the library", book, published);
                return published;
            }

            book = AddSkyhookData(book);

            // we allow adding extra editions, so check if the book already exists
            var dbBook = _bookService.FindById(book.ForeignBookId);
            if (dbBook != null)
            {
                book.UseDbFieldsFrom(dbBook);
            }

            // Remove any import list exclusions preventing addition
            _importListExclusionService.Delete(book.ForeignBookId);
            _importListExclusionService.Delete(book.AuthorMetadata.Value.ForeignAuthorId);

            // Note it's a manual addition so it's not deleted on next refresh
            book.AddOptions.AddType = BookAddType.Manual;
            book.Editions.Value.Single(x => x.Monitored).ManualAdd = true;

            // Add the author if necessary
            var dbAuthor = _authorService.FindById(book.AuthorMetadata.Value.ForeignAuthorId);
            if (dbAuthor == null)
            {
                var author = book.Author.Value;

                author.Metadata.Value.ForeignAuthorId = book.AuthorMetadata.Value.ForeignAuthorId;

                dbAuthor = _addAuthorService.AddAuthor(author, false);
            }

            book.Author = dbAuthor;
            book.AuthorMetadataId = dbAuthor.AuthorMetadataId;
            _bookService.AddBook(book, doRefresh);

            return book;
        }

        public List<Book> AddBooks(List<Book> books, bool doRefresh = true)
        {
            var added = DateTime.UtcNow;
            var addedBooks = new List<Book>();

            foreach (var a in books)
            {
                a.Added = added;
                try
                {
                    addedBooks.Add(AddBook(a, doRefresh));
                }
                catch (Exception ex)
                {
                    // Could be a bad id from an import list
                    _logger.Error(ex, "Failed to import id: {0} - {1}", a.ForeignBookId, a.Title);
                }
            }

            return addedBooks;
        }

        private Book AddSkyhookData(Book newBook)
        {
            if (CanStub(newBook))
            {
                return Stub(newBook);
            }

            // An import list may name only the work; then the version OpenAlexMapper picked stays monitored (#102)
            var editionId = newBook.Editions.Value.SingleOrDefault(x => x.Monitored)?.ForeignEditionId;

            Tuple<string, Book, List<AuthorMetadata>> tuple = null;
            try
            {
                tuple = _bookInfo.GetBookInfo(newBook.ForeignBookId);
            }
            catch (BookNotFoundException)
            {
                _logger.Error("Work {0} was not found in OpenAlex", newBook.ForeignBookId);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("ForeignBookId", "A work with this ID was not found", newBook.ForeignBookId)
                                              });
            }

            newBook.UseMetadataFrom(tuple.Item2);
            newBook.Added = DateTime.UtcNow;

            newBook.Editions = tuple.Item2.Editions.Value;

            if (editionId != null)
            {
                newBook.Editions.Value.ForEach(x => x.Monitored = false);
                newBook.Editions.Value.Single(x => x.ForeignEditionId == editionId).Monitored = true;
            }

            var metadata = tuple.Item3.FirstOrDefault(x => x.ForeignAuthorId == tuple.Item1);
            newBook.AuthorMetadata = metadata;

            return newBook;
        }

        // A search result carries the title, a researcher and the version to monitor: enough to
        // save the work at once. The refresh that adding starts fills in the rest.
        private static bool CanStub(Book newBook)
        {
            return newBook.Title.IsNotNullOrWhiteSpace() &&
                   newBook.AuthorMetadata?.Value?.ForeignAuthorId.IsNotNullOrWhiteSpace() == true &&
                   newBook.AuthorMetadata.Value.Name.IsNotNullOrWhiteSpace() &&
                   newBook.Editions?.Value?.Count(x => x.Monitored) == 1;
        }

        private Book Stub(Book newBook)
        {
            newBook.Title = newBook.Title.CleanSpaces();
            newBook.CleanTitle = newBook.Title.CleanAuthorName();
            newBook.TitleSlug = newBook.TitleSlug.IsNotNullOrWhiteSpace() ? newBook.TitleSlug : newBook.ForeignBookId;
            newBook.Added = DateTime.UtcNow;

            _logger.Debug("Adding {0} from the details given; the background refresh fills in the rest", newBook);

            return newBook;
        }
    }
}
