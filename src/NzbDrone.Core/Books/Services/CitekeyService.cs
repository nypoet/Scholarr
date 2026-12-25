using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Books
{
    public interface ICitekeyService
    {
        void SaveWithKeys(List<Book> books, Action save);
    }

    // Gives each work its citation key once its authors are known, and never changes it after that:
    // people cite from these keys, so a corrected title or a deleted work must not move them (#89)
    public class CitekeyService : ICitekeyService, IHandle<ApplicationStartedEvent>
    {
        // Keys are chosen and saved together, so two refreshes can't pick the same one
        private readonly object _lock = new ();

        private readonly IBookRepository _bookRepository;
        private readonly IWorkAuthorRepository _workAuthorRepository;
        private readonly Logger _logger;

        public CitekeyService(IBookRepository bookRepository, IWorkAuthorRepository workAuthorRepository, Logger logger)
        {
            _bookRepository = bookRepository;
            _workAuthorRepository = workAuthorRepository;
            _logger = logger;
        }

        public void SaveWithKeys(List<Book> books, Action save)
        {
            if (books.All(b => b.Citekey != null))
            {
                save();
                return;
            }

            lock (_lock)
            {
                AssignKeys(books);
                save();
            }
        }

        // Works from before #89, in the order they were added
        public void Handle(ApplicationStartedEvent message)
        {
            lock (_lock)
            {
                var books = _bookRepository.All().Where(b => b.Citekey == null).OrderBy(b => b.Id).ToList();

                if (!books.Any())
                {
                    return;
                }

                var authors = _workAuthorRepository.GetByBooks(books.Select(b => b.Id).ToList()).ToLookup(a => a.BookId);
                books.ForEach(b => b.WorkAuthors = authors[b.Id].ToList());
                AssignKeys(books);

                var assigned = books.Where(b => b.Citekey != null).ToList();
                _bookRepository.SetFields(assigned, b => b.Citekey);
                _logger.Debug("Gave {0} works a citekey", assigned.Count);
            }
        }

        private void AssignKeys(List<Book> books)
        {
            var stored = _bookRepository.GetCitekeys();
            var taken = stored.Values.Concat(books.Select(b => b.Citekey).Where(k => k != null)).ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var book in books.Where(b => b.Citekey == null))
            {
                // A copy read before the key was given must not clear it
                if (stored.TryGetValue(book.Id, out var key))
                {
                    book.Citekey = key;
                    continue;
                }

                var first = book.WorkAuthors?.Value?.FirstOrDefault();

                if (first == null)
                {
                    continue;
                }

                key = Citekey.For(WorkFields.LastName(first.Name), book.Title, book.ReleaseDate?.Year);
                book.Citekey = Citekey.Unique(key.IsNullOrWhiteSpace() ? book.ForeignBookId : key, taken);
                taken.Add(book.Citekey);
            }
        }
    }
}
