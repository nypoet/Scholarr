import moment from 'moment';

export const PUBLISHED = 'published';
export const FOUND = 'found';

// A publication date is a day without a time zone, stored as midnight UTC. Reading it as a moment
// in time would show it a day early west of Greenwich.
export function getPublicationDay(book) {
  return moment(moment.utc(book.releaseDate).format('YYYY-MM-DD'));
}

// The day a paper is listed under
export function getCalendarDay(book, dateBy) {
  return dateBy === FOUND ? moment(book.added).startOf('day') : getPublicationDay(book);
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

export function sortNewestFirst(books, dateBy) {
  return [...books].sort((a, b) =>
    getCalendarDay(b, dateBy) - getCalendarDay(a, dateBy) || a.title.localeCompare(b.title));
}
