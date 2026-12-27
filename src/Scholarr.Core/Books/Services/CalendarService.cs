using System;
using System.Collections.Generic;
using System.Linq;

namespace Scholarr.Core.Books
{
    public interface ICalendarService
    {
        List<(Work Work, List<CalendarEntry> Entries)> GetEntries(DateTime start, DateTime end, bool includeUnmonitored, bool byDateFound);
    }

    // The works to list between two dates, with their new versions (#114). OpenAlex dates a work by
    // its journal version when it has one, so only the arXiv version has a date of its own.
    public class CalendarService : ICalendarService
    {
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;

        public CalendarService(IWorkService workService, IWorkVersionService workVersionService)
        {
            _workService = workService;
            _workVersionService = workVersionService;
        }

        public List<(Work Work, List<CalendarEntry> Entries)> GetEntries(DateTime start, DateTime end, bool includeUnmonitored, bool byDateFound)
        {
            // A version's date is a day in UTC; the days found can start and end at any hour
            var firstDay = start.ToUniversalTime().Date;
            var lastDay = end.ToUniversalTime().Date;

            var published = _workService.WorksBetweenDates(start, end, includeUnmonitored);
            var found = byDateFound ? _workService.WorksFoundBetweenDates(start, end, includeUnmonitored) : new List<Work>();
            var updated = _workService.WorksWithArxivVersionBetweenDates(firstDay, lastDay.AddDays(1).AddSeconds(-1), includeUnmonitored);

            var publishedIds = published.Select(b => b.Id).ToHashSet();
            var foundIds = found.Select(b => b.Id).ToHashSet();
            var updatedIds = updated.Select(b => b.Id).ToHashSet();

            var works = published.Concat(found).Concat(updated).DistinctBy(b => b.Id).ToList();
            var workVersions = _workVersionService.GetWorkVersionsByWork(works.Select(b => b.Id)).ToLookup(e => e.BookId);

            return works.Select(b => (Work: b, Entries: Entries(b).ToList())).Where(x => x.Entries.Any()).ToList();

            IEnumerable<CalendarEntry> Entries(Work work)
            {
                var arxiv = workVersions[work.Id].Where(e => e.ArxivVersion != null).MaxBy(e => e.ReleaseDate);
                var isJournalVersion = arxiv != null && workVersions[work.Id].Any(e => e.VersionType == VersionType.Published);

                if (foundIds.Contains(work.Id))
                {
                    yield return new CalendarEntry(CalendarEntryType.Found, work.Added);
                }

                // By day found, only what came out after that is news
                if (publishedIds.Contains(work.Id) && (!byDateFound || (isJournalVersion && work.ReleaseDate > work.Added)))
                {
                    yield return new CalendarEntry(isJournalVersion ? CalendarEntryType.Published : CalendarEntryType.Work, work.ReleaseDate.Value);
                }

                if (updatedIds.Contains(work.Id) &&
                    arxiv?.ReleaseDate != null &&
                    arxiv.ReleaseDate.Value.Date >= firstDay &&
                    arxiv.ReleaseDate.Value.Date <= lastDay &&
                    arxiv.ReleaseDate.Value.Date != work.ReleaseDate?.Date &&
                    (!byDateFound || arxiv.ReleaseDate > work.Added))
                {
                    yield return new CalendarEntry(CalendarEntryType.ArxivVersion, arxiv.ReleaseDate.Value, arxiv.ArxivVersion);
                }
            }
        }
    }
}
