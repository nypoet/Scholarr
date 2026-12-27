import moment from 'moment';

export const PUBLISHED = 'published';
export const FOUND = 'found';

// A publication date is a day without a time zone, stored in UTC. Reading it as a moment in time
// would show it a day early west of Greenwich.
function getUtcDay(date) {
  return moment(moment.utc(date).format('YYYY-MM-DD'));
}

export function getPublicationDay(book) {
  return getUtcDay(book.releaseDate);
}

// The day a calendar entry is listed under. The day found is the only one that is a moment in time.
export function getEntryDay(entry) {
  return entry.type === 'found' ? moment(entry.date).startOf('day') : getUtcDay(entry.date);
}

// The start and end to ask the API for, to get every paper on the days from start to end
export function getRequestRange(start, end, dateBy) {
  if (dateBy === FOUND) {
    return { start, end };
  }

  return {
    start: moment(start).format('YYYY-MM-DD[T00:00:00Z]'),
    end: moment(end).format('YYYY-MM-DD[T23:59:59Z]')
  };
}

// Every entry of every paper, the newest day first
export function listEntries(books) {
  return books
    .flatMap((book) => book.calendarEntries.map((entry) => ({
      key: `${book.id}-${entry.type}`,
      book,
      entry,
      day: getEntryDay(entry)
    })))
    .sort((a, b) => b.day - a.day || a.book.title.localeCompare(b.book.title));
}
