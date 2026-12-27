import { describe, expect, it } from '@jest/globals';
import moment from 'moment';
import { FOUND, getEntryDay, getRequestRange, listEntries, PUBLISHED } from './calendarDates';

// Runs in New York time, see jest.config.js
describe('calendarDates', () => {
  const day = (type, date) => getEntryDay({ type, date }).format('YYYY-MM-DD');

  it('runs west of Greenwich', () => {
    expect(moment('2026-12-19T00:00:00Z').date()).toBe(18);
  });

  it('keeps publication and version dates on their own day', () => {
    expect(day('work', '2026-12-19T00:00:00Z')).toBe('2026-12-19');
    expect(day('published', '2026-12-19T00:00:00Z')).toBe('2026-12-19');
    expect(day('arxivVersion', '2026-12-18T01:30:37Z')).toBe('2026-12-18');
  });

  it('shows the day found in local time', () => {
    expect(day('found', '2026-12-21T02:30:00Z')).toBe('2026-12-20');
  });

  it('asks for whole publication days, and for local days by day found', () => {
    const start = moment('2026-12-01').startOf('day').toISOString();
    const end = moment('2026-12-31').endOf('day').toISOString();

    expect(getRequestRange(start, end, PUBLISHED)).toEqual({ start: '2026-12-01T00:00:00Z', end: '2026-12-31T23:59:59Z' });
    expect(getRequestRange(start, end, FOUND)).toEqual({ start, end });
  });

  it('lists every entry of a paper, newest first, and the same day by title', () => {
    const books = [
      { id: 1, title: 'B', calendarEntries: [{ type: 'work', date: '2026-12-01T00:00:00Z' }, { type: 'arxivVersion', arxivVersion: 3, date: '2026-12-19T08:00:00Z' }] },
      { id: 2, title: 'A', calendarEntries: [{ type: 'published', date: '2026-12-19T00:00:00Z' }] }
    ];

    expect(listEntries(books).map((e) => e.key)).toEqual(['2-published', '1-arxivVersion', '1-work']);
  });
});
