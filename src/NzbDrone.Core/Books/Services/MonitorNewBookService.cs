using System;
using System.Collections.Generic;
using System.Linq;
using NLog;

namespace NzbDrone.Core.Books
{
    public interface IMonitorNewBookService
    {
        bool ShouldMonitorNewBook(Book addedBook, List<Book> existingBooks, NewItemMonitorTypes author);
        void MonitorForCoAuthors(List<Book> addedBooks, Author home);
    }

    public class MonitorNewBookService : IMonitorNewBookService
    {
        private readonly IAuthorService _authorService;
        private readonly IBookService _bookService;
        private readonly Logger _logger;

        public MonitorNewBookService(IAuthorService authorService, IBookService bookService, Logger logger)
        {
            _authorService = authorService;
            _bookService = bookService;
            _logger = logger;
        }

        public bool ShouldMonitorNewBook(Book addedBook, List<Book> existingBooks, NewItemMonitorTypes monitorNewItems)
        {
            if (monitorNewItems == NewItemMonitorTypes.None)
            {
                return false;
            }

            if (monitorNewItems == NewItemMonitorTypes.All)
            {
                return true;
            }

            if (monitorNewItems == NewItemMonitorTypes.New)
            {
                var newest = existingBooks.MaxBy(x => x.ReleaseDate ?? DateTime.MinValue)?.ReleaseDate ?? DateTime.MinValue;

                return (addedBook.ReleaseDate ?? DateTime.MinValue) >= newest;
            }

            throw new NotImplementedException($"Unknown new item monitor type {monitorNewItems}");
        }

        // Switches on new works that the home researcher's choice left off, but that a monitored
        // co-author's choice for new works asks for (#92)
        public void MonitorForCoAuthors(List<Book> addedBooks, Author home)
        {
            var off = addedBooks.Where(b => !b.Monitored && b.WorkAuthors?.Value != null).ToList();

            if (!off.Any())
            {
                return;
            }

            foreach (var coAuthor in _authorService.GetAllAuthors().Where(a => a.Id != home.Id && a.Monitored && a.MonitorNewItems != NewItemMonitorTypes.None))
            {
                var shared = off.Where(b => b.WorkAuthors.Value.Any(w => w.ForeignAuthorId == coAuthor.ForeignAuthorId)).ToList();

                if (!shared.Any())
                {
                    continue;
                }

                var existing = _bookService.GetLinkedBooks(coAuthor.Id);

                foreach (var book in shared.Where(b => ShouldMonitorNewBook(b, existing, coAuthor.MonitorNewItems)))
                {
                    book.Monitored = true;
                }
            }
        }
    }
}
