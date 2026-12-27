import { describe, expect, it } from '@jest/globals';
import moment from 'moment';
import getMissingWorkIds from './getMissingWorkIds';

const start = moment('2026-12-01').startOf('day').toISOString();
const end = moment('2026-12-31').endOf('day').toISOString();
const researchers = [{ id: 3, foreignResearcherId: 'A3', monitored: true }, { id: 1, foreignResearcherId: 'A1', monitored: false }];

function paper(changes) {
  const releaseDate = changes?.releaseDate ?? '2026-12-19T00:00:00Z';

  return {
    id: 5,
    researcherId: 3,
    authors: [],
    monitored: true,
    releaseDate,
    statistics: { workFileCount: 0 },
    calendarEntries: [{ type: 'work', date: releaseDate }],
    ...changes
  };
}

function missing(work, queueDetails = []) {
  return getMissingWorkIds({ start, end, works: [work], researchers, queueDetails });
}

describe('getMissingWorkIds', () => {
  it('finds a monitored paper without a file', () => {
    // Published long ago, so the paper is out whatever today's date is
    const work = paper({ releaseDate: '2020-12-19T00:00:00Z', calendarEntries: [{ type: 'found', date: '2026-12-19T12:00:00Z' }] });

    expect(missing(work)).toEqual([5]);
    expect(missing({ ...work, statistics: { workFileCount: 1 } })).toEqual([]);
    expect(missing({ ...work, grabbed: true })).toEqual([]);
    expect(missing(work, [{ work: { id: 5 } }])).toEqual([]);
    expect(missing(work, [{}])).toEqual([5]);
  });

  it('leaves out unmonitored papers and researchers', () => {
    const work = paper({ releaseDate: '2020-12-19T00:00:00Z', calendarEntries: [{ type: 'found', date: '2026-12-19T12:00:00Z' }] });

    expect(missing({ ...work, monitored: false })).toEqual([]);
    expect(missing({ ...work, researcherId: 1 })).toEqual([]);
  });

  it('leaves out papers from other months and papers that are not out yet', () => {
    expect(missing(paper({ releaseDate: '2020-11-30T00:00:00Z' }))).toEqual([]);
    expect(missing(paper({ releaseDate: '2999-12-19T00:00:00Z', calendarEntries: [{ type: 'found', date: '2026-12-19T12:00:00Z' }] }))).toEqual([]);
  });
});
