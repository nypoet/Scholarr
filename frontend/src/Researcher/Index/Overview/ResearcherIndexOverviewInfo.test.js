import { describe, expect, it, jest } from '@jest/globals';
import { getInfoHeight } from './ResearcherIndexOverviewInfo';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

describe('getInfoHeight', () => {
  const line = getInfoHeight({}, 'sortName');
  const lines = (...args) => getInfoHeight(...args) / line - 1;

  it('has room for every line that is switched on', () => {
    expect(lines({ showMonitored: true, showResearcherCitations: true, showPath: false }, 'sortName')).toBe(2);
  });

  it('has room for the line the list is sorted by, once', () => {
    expect(lines({ showMonitored: true }, 'hIndex')).toBe(2);
    expect(lines({ showResearcherHIndex: true }, 'hIndex')).toBe(1);
  });
});
