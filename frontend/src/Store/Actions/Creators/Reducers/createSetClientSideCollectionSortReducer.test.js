import { describe, expect, it } from '@jest/globals';
import { sortDirections } from 'Helpers/Props';
import createSetClientSideCollectionSortReducer from './createSetClientSideCollectionSortReducer';

const reducer = createSetClientSideCollectionSortReducer('books');

function state(sortKey, sortDirection) {
  return {
    books: {
      sortKey,
      sortDirection,
      columns: [
        { name: 'title' },
        { name: 'citationCount', firstSortDirection: sortDirections.DESCENDING }
      ]
    }
  };
}

function sort(current, sortKey) {
  const { books } = reducer(current, { payload: { sortKey } });

  return [books.sortKey, books.sortDirection];
}

describe('client-side collection sort', () => {
  it('starts a column with its preferred direction', () => {
    expect(sort(state('title', sortDirections.ASCENDING), 'citationCount'))
      .toEqual(['citationCount', sortDirections.DESCENDING]);
  });

  it('keeps the current direction for other columns', () => {
    expect(sort(state('citationCount', sortDirections.DESCENDING), 'title'))
      .toEqual(['title', sortDirections.DESCENDING]);
    expect(sort(state('releaseDate', sortDirections.ASCENDING), 'title'))
      .toEqual(['title', sortDirections.ASCENDING]);
  });

  it('flips the direction when the same column is chosen again', () => {
    expect(sort(state('citationCount', sortDirections.DESCENDING), 'citationCount'))
      .toEqual(['citationCount', sortDirections.ASCENDING]);
  });
});
