import { describe, expect, it } from '@jest/globals';
import moment from 'moment';
import getMissingBookIds from './getMissingBookIds';

const start = moment('2026-12-01').startOf('day').toISOString();
const end = moment('2026-12-31').endOf('day').toISOString();
const authors = [{ id: 3, foreignAuthorId: 'A3', monitored: true }, { id: 1, foreignAuthorId: 'A1', monitored: false }];

function paper(changes) {
  const releaseDate = changes?.releaseDate ?? '2026-12-19T00:00:00Z';

  return {
    id: 5,
    authorId: 3,
    authors: [],
    monitored: true,
    releaseDate,
    statistics: { bookFileCount: 0 },
    calendarEntries: [{ type: 'work', date: releaseDate }],
    ...changes
  };
}

function missing(book, queueDetails = []) {
  return getMissingBookIds({ start, end, books: [book], authors, queueDetails });
}

describe('getMissingBookIds', () => {
  it('finds a monitored paper without a file', () => {
    // Published long ago, so the paper is out whatever today's date is
    const book = paper({ releaseDate: '2020-12-19T00:00:00Z', calendarEntries: [{ type: 'found', date: '2026-12-19T12:00:00Z' }] });

    expect(missing(book)).toEqual([5]);
    expect(missing({ ...book, statistics: { bookFileCount: 1 } })).toEqual([]);
    expect(missing({ ...book, grabbed: true })).toEqual([]);
    expect(missing(book, [{ book: { id: 5 } }])).toEqual([]);
    expect(missing(book, [{}])).toEqual([5]);
  });

  it('leaves out unmonitored papers and researchers', () => {
    const book = paper({ releaseDate: '2020-12-19T00:00:00Z', calendarEntries: [{ type: 'found', date: '2026-12-19T12:00:00Z' }] });

    expect(missing({ ...book, monitored: false })).toEqual([]);
    expect(missing({ ...book, authorId: 1 })).toEqual([]);
  });

  it('leaves out papers from other months and papers that are not out yet', () => {
    expect(missing(paper({ releaseDate: '2020-11-30T00:00:00Z' }))).toEqual([]);
    expect(missing(paper({ releaseDate: '2999-12-19T00:00:00Z', calendarEntries: [{ type: 'found', date: '2026-12-19T12:00:00Z' }] }))).toEqual([]);
  });
});
