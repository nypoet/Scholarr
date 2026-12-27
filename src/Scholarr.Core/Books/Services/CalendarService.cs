using System;
using System.Collections.Generic;
using System.Linq;

namespace Scholarr.Core.Books
{
    public interface ICalendarService
    {
        List<(Book Book, List<CalendarEntry> Entries)> GetEntries(DateTime start, DateTime end, bool includeUnmonitored, bool byDateFound);
    }

    // The works to list between two dates, with their new versions (#114). OpenAlex dates a work by
    // its journal version when it has one, so only the arXiv version has a date of its own.
    public class CalendarService : ICalendarService
    {
        private readonly IBookService _bookService;
        private readonly IEditionService _editionService;

        public CalendarService(IBookService bookService, IEditionService editionService)
        {
            _bookService = bookService;
            _editionService = editionService;
        }

        public List<(Book Book, List<CalendarEntry> Entries)> GetEntries(DateTime start, DateTime end, bool includeUnmonitored, bool byDateFound)
        {
            // A version's date is a day in UTC; the days found can start and end at any hour
            var firstDay = start.ToUniversalTime().Date;
            var lastDay = end.ToUniversalTime().Date;

            var published = _bookService.BooksBetweenDates(start, end, includeUnmonitored);
            var found = byDateFound ? _bookService.BooksFoundBetweenDates(start, end, includeUnmonitored) : new List<Book>();
            var updated = _bookService.BooksWithArxivVersionBetweenDates(firstDay, lastDay.AddDays(1).AddSeconds(-1), includeUnmonitored);

            var publishedIds = published.Select(b => b.Id).ToHashSet();
            var foundIds = found.Select(b => b.Id).ToHashSet();
            var updatedIds = updated.Select(b => b.Id).ToHashSet();

            var books = published.Concat(found).Concat(updated).DistinctBy(b => b.Id).ToList();
            var editions = _editionService.GetEditionsByBook(books.Select(b => b.Id)).ToLookup(e => e.BookId);

            return books.Select(b => (Book: b, Entries: Entries(b).ToList())).Where(x => x.Entries.Any()).ToList();

            IEnumerable<CalendarEntry> Entries(Book book)
            {
                var arxiv = editions[book.Id].Where(e => e.ArxivVersion != null).MaxBy(e => e.ReleaseDate);
                var isJournalVersion = arxiv != null && editions[book.Id].Any(e => e.VersionType == VersionType.Published);

                if (foundIds.Contains(book.Id))
                {
                    yield return new CalendarEntry(CalendarEntryType.Found, book.Added);
                }

                // By day found, only what came out after that is news
                if (publishedIds.Contains(book.Id) && (!byDateFound || (isJournalVersion && book.ReleaseDate > book.Added)))
                {
                    yield return new CalendarEntry(isJournalVersion ? CalendarEntryType.Published : CalendarEntryType.Work, book.ReleaseDate.Value);
                }

                if (updatedIds.Contains(book.Id) &&
                    arxiv?.ReleaseDate != null &&
                    arxiv.ReleaseDate.Value.Date >= firstDay &&
                    arxiv.ReleaseDate.Value.Date <= lastDay &&
                    arxiv.ReleaseDate.Value.Date != book.ReleaseDate?.Date &&
                    (!byDateFound || arxiv.ReleaseDate > book.Added))
                {
                    yield return new CalendarEntry(CalendarEntryType.ArxivVersion, arxiv.ReleaseDate.Value, arxiv.ArxivVersion);
                }
            }
        }
    }
}
