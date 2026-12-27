import { describe, expect, it, jest } from '@jest/globals';
import filterCollection from 'Utilities/Array/filterCollection';
import sortCollection from 'Utilities/Array/sortCollection';
import { researcherStatFilterPredicates, researcherStatSortPredicates } from './researcherStatColumns';

import 'polyfills';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

const researchers = [
  { id: 1, citationCount: 0, hIndex: 0, disambiguation: 'fordham university' },
  { id: 2 },
  { id: 3, citationCount: 5319, hIndex: 32, disambiguation: 'Fordham University' },
  { id: 4, citationCount: 93462, hIndex: null, disambiguation: 'University of California' }
];

const sort = (sortKey, sortDirection) => sortCollection(researchers, {
  sortKey,
  sortDirection,
  sortPredicates: researcherStatSortPredicates
}).map(({ id }) => id);

const filter = (key, type, value) => filterCollection(researchers, {
  selectedFilterKey: 'test',
  filters: [{ key: 'test', filters: [{ key, type, value }] }],
  customFilters: [],
  filterPredicates: researcherStatFilterPredicates
}).map(({ id }) => id);

describe('researcherStatColumns', () => {
  it('sorts researchers without numbers after those with none', () => {
    expect(sort('citationCount', 'descending')).toEqual([4, 3, 1, 2]);
  });

  it('sorts institutions without regard to case', () => {
    expect(sort('disambiguation', 'ascending')).toEqual([2, 1, 3, 4]);
  });

  it('does not match an unknown number', () => {
    expect(filter('citationCount', 'lessThan', 6000)).toEqual([1, 3]);
    expect(filter('hIndex', 'greaterThanOrEqual', 0)).toEqual([1, 3]);
    expect(filter('hIndex', 'notEqual', 32)).toEqual([1]);
  });

  it('filters by institution, also when some are unknown', () => {
    expect(filter('disambiguation', 'contains', 'Fordham')).toEqual([1, 3]);
    expect(filter('disambiguation', 'notContains', 'Fordham')).toEqual([2, 4]);
  });
});
