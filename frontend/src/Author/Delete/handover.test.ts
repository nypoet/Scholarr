import { describe, expect, it } from '@jest/globals';
import { WorkAuthor } from 'Book/workAuthors';
import { handovers, ownFiles, totalOwnFiles } from './handover';

const researcher = (id: number, added: string) => ({
  id,
  foreignAuthorId: `A${id}`,
  authorName: `Researcher ${id}`,
  added,
});

const work = (authorId: number, ...ids: string[]) => ({
  authorId,
  authors: ids.map(
    (foreignAuthorId, i): WorkAuthor => ({
      position: i + 1,
      name: foreignAuthorId,
      lastName: foreignAuthorId,
      foreignAuthorId,
    })
  ),
});

// Added in the order 3, 1, 2
const library = [
  researcher(1, '2026-12-02T10:00:00Z'),
  researcher(2, '2026-12-03T10:00:00Z'),
  researcher(3, '2026-12-01T10:00:00Z'),
];

const counts = (works: ReturnType<typeof work>[], ...deleted: number[]) =>
  handovers(works, library, deleted).map(({ id, count }) => [id, count]);

describe('shared works of a deleted researcher (#94)', () => {
  it('names each co-author who gets works, most works first', () => {
    const works = [
      work(1, 'A1', 'A3'),
      work(1, 'A2', 'A1'),
      work(1, 'A1', 'A2', 'A99'),
    ];

    expect(handovers(works, library, [1])).toEqual([
      { id: 2, name: 'Researcher 2', count: 2 },
      { id: 3, name: 'Researcher 3', count: 1 },
    ]);
  });

  it('gives a work to the co-author who was added first', () => {
    expect(counts([work(1, 'A2', 'A1', 'A3')], 1)).toEqual([[3, 1]]);
  });

  it('takes the lower ID when two were added together', () => {
    const same = [2, 1, 3].map((id) => researcher(id, '2026-12-01T10:00:00Z'));

    expect(handovers([work(3, 'A2', 'A1', 'A3')], same, [3])[0].id).toBe(1);
  });

  it('leaves out works that stay or have no co-author in the library', () => {
    const works = [work(2, 'A1', 'A2'), work(1, 'A1', 'A99'), work(1)];

    expect(counts(works, 1)).toEqual([]);
    expect(handovers([{ authorId: 1 }], library, [1])).toEqual([]);
  });

  it('gives works only to researchers who are not deleted too', () => {
    const works = [
      work(1, 'A1', 'A3'),
      work(1, 'A1', 'A2', 'A3'),
      work(3, 'A3', 'A2'),
    ];

    expect(counts(works, 1, 3)).toEqual([[2, 2]]);
    expect(counts(works, 1, 2, 3)).toEqual([]);
  });

  it('counts only the files kept under the researcher', () => {
    const sharedBooks = [
      { bookFileCount: 1, sizeOnDisk: 30 },
      { bookFileCount: 0, sizeOnDisk: 0 },
    ];

    expect(
      ownFiles({ bookFileCount: 3, sizeOnDisk: 100, sharedBooks })
    ).toEqual({ bookFileCount: 2, sizeOnDisk: 70 });
    expect(ownFiles({})).toEqual({ bookFileCount: 0, sizeOnDisk: 0 });
  });

  it('counts a file shared by two deleted researchers once (#96)', () => {
    const home = { statistics: { bookFileCount: 3, sizeOnDisk: 100 } };
    const coAuthor = {
      statistics: {
        bookFileCount: 2,
        sizeOnDisk: 50,
        sharedBooks: [{ bookFileCount: 1, sizeOnDisk: 30 }],
      },
    };

    expect(totalOwnFiles([home, coAuthor, {}])).toEqual({
      bookFileCount: 4,
      sizeOnDisk: 120,
    });
  });
});
