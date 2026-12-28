import { describe, expect, it } from '@jest/globals';
import countLeftFiles from './countLeftFiles';

const found = {
  items: [
    { foreignResearcherId: 'A1', fileCount: 23 },
    { foreignResearcherId: 'A2', fileCount: 2 }
  ],
  leftFiles: 3
};

describe('countLeftFiles', () => {
  it('counts only the files nobody was found for when everyone is chosen', () => {
    expect(countLeftFiles(found, ['A1', 'A2'])).toBe(3);
  });

  it('adds the files of researchers who are not chosen', () => {
    expect(countLeftFiles(found, ['A1'])).toBe(5);
    expect(countLeftFiles(found, [])).toBe(28);
  });
});
