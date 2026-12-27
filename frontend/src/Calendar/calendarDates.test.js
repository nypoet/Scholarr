import { describe, expect, it } from '@jest/globals';
import moment from 'moment';
import { FOUND, getCalendarDay, getRequestRange, PUBLISHED, sortNewestFirst } from './calendarDates';

// Runs in New York time, see jest.config.js
describe('calendarDates', () => {
  const paper = { title: 'A', releaseDate: '2026-12-19T00:00:00Z', added: '2026-12-21T02:30:00Z' };

  it('runs west of Greenwich', () => {
    expect(moment('2026-12-19T00:00:00Z').date()).toBe(18);
  });

  it('keeps a publication date on its own day', () => {
    expect(getCalendarDay(paper, PUBLISHED).format('YYYY-MM-DD')).toBe('2026-12-19');
    expect(getCalendarDay({ releaseDate: '2026-12-18T16:30:37Z' }, PUBLISHED).format('YYYY-MM-DD')).toBe('2026-12-18');
  });

  it('shows the day found in local time', () => {
    expect(getCalendarDay(paper, FOUND).format('YYYY-MM-DD')).toBe('2026-12-20');
  });

  it('asks for whole publication days, and for local days by day found', () => {
    const start = moment('2026-12-01').startOf('day').toISOString();
    const end = moment('2026-12-31').endOf('day').toISOString();

    expect(getRequestRange(start, end, PUBLISHED)).toEqual({ start: '2026-12-01T00:00:00Z', end: '2026-12-31T23:59:59Z' });
    expect(getRequestRange(start, end, FOUND)).toEqual({ start, end });
  });

  it('lists the newest first, and the same day by title', () => {
    const books = [
      { title: 'C', releaseDate: '2026-12-01T00:00:00Z' },
      { title: 'B', releaseDate: '2026-12-19T08:00:00Z' },
      paper
    ];

    expect(sortNewestFirst(books, PUBLISHED).map((b) => b.title)).toEqual(['A', 'B', 'C']);
  });
});
