import { describe, expect, it } from '@jest/globals';
import authorTotals from './authorTotals';

const shared = {
  bookId: 7,
  homeAuthorId: 1,
  bookCount: 1,
  bookFileCount: 1,
  sizeOnDisk: 100,
};
const home = {
  id: 1,
  statistics: {
    bookCount: 5,
    bookFileCount: 2,
    sizeOnDisk: 300,
    sharedBooks: [],
  },
};
const coAuthor = (id: number) => ({
  id,
  statistics: {
    bookCount: 3,
    bookFileCount: 1,
    sizeOnDisk: 100,
    sharedBooks: [shared],
  },
});

describe('authorTotals', () => {
  it('counts a shared work and its file once', () => {
    expect(authorTotals([home, coAuthor(2), coAuthor(3)])).toEqual({
      books: 9,
      bookFiles: 2,
      totalFileSize: 300,
    });
  });

  it('still counts it when its home researcher is filtered out', () => {
    expect(authorTotals([coAuthor(2)])).toEqual({
      books: 3,
      bookFiles: 1,
      totalFileSize: 100,
    });
    expect(authorTotals([coAuthor(2), coAuthor(3)])).toEqual({
      books: 5,
      bookFiles: 1,
      totalFileSize: 100,
    });
  });

  it('accepts a researcher without numbers yet', () => {
    expect(authorTotals([{ id: 1 }])).toEqual({
      books: 0,
      bookFiles: 0,
      totalFileSize: 0,
    });
  });
});
