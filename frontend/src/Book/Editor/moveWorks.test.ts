import { describe, expect, it } from '@jest/globals';
import { WorkAuthor } from 'Book/workAuthors';
import { moveOptions, movePlan } from './moveWorks';

const hayajneh = { id: 3, foreignAuthorId: 'A3', authorName: 'Hayajneh' };
const mohd = { id: 4, foreignAuthorId: 'A4', authorName: 'Mohd' };
const tao = { id: 1, foreignAuthorId: 'A1', authorName: 'Tao' };

const work = (
  id: number,
  authorId: number,
  files: number,
  ...ids: string[]
) => ({
  id,
  authorId,
  authors: ids.map(
    (foreignAuthorId, i): WorkAuthor => ({
      position: i + 1,
      name: foreignAuthorId,
      lastName: foreignAuthorId,
      foreignAuthorId,
    })
  ),
  statistics: { bookFileCount: files },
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
    expect(movePlan([{ id: 14, authorId: 3 }], mohd)).toEqual({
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
