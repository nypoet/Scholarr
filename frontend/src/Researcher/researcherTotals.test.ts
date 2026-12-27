import { describe, expect, it } from '@jest/globals';
import researcherTotals from './researcherTotals';

const shared = {
  workId: 7,
  homeResearcherId: 1,
  workCount: 1,
  workFileCount: 1,
  sizeOnDisk: 100,
};
const home = {
  id: 1,
  statistics: {
    workCount: 5,
    workFileCount: 2,
    sizeOnDisk: 300,
    sharedWorks: [],
  },
};
const coAuthor = (id: number) => ({
  id,
  statistics: {
    workCount: 3,
    workFileCount: 1,
    sizeOnDisk: 100,
    sharedWorks: [shared],
  },
});

describe('researcherTotals', () => {
  it('counts a shared work and its file once', () => {
    expect(researcherTotals([home, coAuthor(2), coAuthor(3)])).toEqual({
      works: 9,
      workFiles: 2,
      totalFileSize: 300,
    });
  });

  it('still counts it when its home researcher is filtered out', () => {
    expect(researcherTotals([coAuthor(2)])).toEqual({
      works: 3,
      workFiles: 1,
      totalFileSize: 100,
    });
    expect(researcherTotals([coAuthor(2), coAuthor(3)])).toEqual({
      works: 5,
      workFiles: 1,
      totalFileSize: 100,
    });
  });

  it('accepts a researcher without numbers yet', () => {
    expect(researcherTotals([{ id: 1 }])).toEqual({
      works: 0,
      workFiles: 0,
      totalFileSize: 0,
    });
  });
});
