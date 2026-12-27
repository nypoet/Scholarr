import { describe, expect, it } from '@jest/globals';
import migrateNames from './migrateNames';

describe('migrateNames (#132)', () => {
  it('keeps saved views under the new names', () => {
    expect(migrateNames({
      authorIndex: { sortKey: 'nextBook', view: 'table', columns: [{ name: 'bookProgress', isVisible: false }] },
      bookIndex: { selectedFilterKey: 4, posterOptions: { showAuthor: true }, columns: [{ name: 'authorName', isVisible: true }] },
      bookshelf: { selectedFilterKey: 'monitored' },
      history: { selectedFilterKey: 'bookFileImported' },
      wanted: { missing: { sortKey: 'authorMetadata.sortName', columns: [{ name: 'books.title', isVisible: true }] } },
      search: { bookDefaults: { monitor: 'all' } }
    })).toEqual({
      researcherIndex: { sortKey: 'nextWork', view: 'table', columns: [{ name: 'workProgress', isVisible: false }] },
      workIndex: { selectedFilterKey: 4, posterOptions: { showResearcher: true }, columns: [{ name: 'researcherName', isVisible: true }] },
      monitoring: { selectedFilterKey: 'monitored' },
      history: { selectedFilterKey: 'workFileImported' },
      wanted: { missing: { sortKey: 'researcherMetadata.sortName', columns: [{ name: 'works.title', isVisible: true }] } },
      search: { workDefaults: { monitor: 'all' } }
    });
  });

  it('leaves a paper\'s own authors and chosen values alone', () => {
    const state = { workIndex: { columns: [{ name: 'authors', isVisible: true }] }, search: { root: '/books/author' } };

    expect(migrateNames(state)).toEqual(state);
    expect(migrateNames(null)).toBeNull();
  });
});
