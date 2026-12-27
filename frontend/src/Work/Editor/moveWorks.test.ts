import { describe, expect, it } from '@jest/globals';
import { WorkAuthor } from 'Work/workAuthors';
import { moveOptions, movePlan } from './moveWorks';

const hayajneh = {
  id: 3,
  foreignResearcherId: 'A3',
  researcherName: 'Hayajneh',
};
const mohd = { id: 4, foreignResearcherId: 'A4', researcherName: 'Mohd' };
const tao = { id: 1, foreignResearcherId: 'A1', researcherName: 'Tao' };

const work = (
  id: number,
  researcherId: number,
  files: number,
  ...ids: string[]
) => ({
  id,
  researcherId,
  authors: ids.map(
    (foreignResearcherId, i): WorkAuthor => ({
      position: i + 1,
      name: foreignResearcherId,
      lastName: foreignResearcherId,
      foreignResearcherId,
    })
  ),
  statistics: { workFileCount: files },
});

const works = [
  work(10, 3, 1, 'A3', 'A4'),
  work(11, 3, 0, 'A4', 'A3'),
  work(12, 3, 1, 'A3', 'A99'),
  work(13, 4, 1, 'A3', 'A4'),
];

describe('moving many works (#95)', () => {
  it('plans what moves, with its files, and what stays', () => {
    expect(movePlan(works, mohd)).toEqual({
      moving: [10, 11],
      files: 1,
      already: 1,
      notAuthor: 1,
    });
  });

  it('counts works without authors or statistics', () => {
    expect(movePlan([{ id: 14, researcherId: 3 }], mohd)).toEqual({
      moving: [],
      files: 0,
      already: 0,
      notAuthor: 1,
    });
  });

  it('offers the researchers who can take most first', () => {
    expect(moveOptions(works, [tao, hayajneh, mohd])).toEqual([
      { key: '4', value: 'Mohd (2)' },
      { key: '3', value: 'Hayajneh (1)' },
    ]);
  });

  it('offers nobody when nothing can move', () => {
    expect(moveOptions([works[2]], [tao, hayajneh, mohd])).toEqual([]);
    expect(moveOptions([], [mohd])).toEqual([]);
  });
});
