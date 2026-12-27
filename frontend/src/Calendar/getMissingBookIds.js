import { hasMonitoredResearcher } from 'Book/workAuthors';
import isBefore from 'Utilities/Date/isBefore';
import { getEntryDay, getPublicationDay } from './calendarDates';

// The papers from start to end that the calendar marks as missing: monitored, out, without a file
// and not being downloaded. The search itself doesn't check whether a paper is monitored.
function getMissingBookIds({ start, end, books, authors, queueDetails }) {
  const monitoredIds = new Set(authors.filter((a) => a.monitored).map((a) => a.foreignAuthorId));
  const queuedIds = new Set(queueDetails.filter((details) => details.book).map((details) => details.book.id));

  return books
    .filter((book) =>
      book.monitored &&
      hasMonitoredResearcher(book.authors, authors.find((a) => a.id === book.authorId), monitoredIds) &&
      !book.statistics?.bookFileCount &&
      !book.grabbed &&
      !queuedIds.has(book.id) &&
      isBefore(getPublicationDay(book)) &&
      book.calendarEntries.some((entry) => getEntryDay(entry).isBetween(start, end, undefined, '[]')))
    .map((book) => book.id);
}

export default getMissingBookIds;
