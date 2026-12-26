import { describe, expect, it, jest } from '@jest/globals';
import { mergedNote } from './mergedPreprints';

jest.mock('Utilities/String/translate', () => ({
  __esModule: true,
  default: (key: string, tokens?: object) =>
    tokens ? `${key} ${JSON.stringify(tokens)}` : key,
}));

const preprint = {
  foreignBookId: 'W1',
  title: 'The Mobius and Nilsequences Conjecture',
  releaseDate: '2008-07-10T00:00:00Z',
};

describe('mergedNote', () => {
  it('names the preprint when its title differs', () => {
    expect(mergedNote(preprint, 'The Möbius function')).toBe(
      'MergedPreprintTitleYear {"title":"The Mobius and Nilsequences Conjecture","year":"2008"}'
    );
    expect(
      mergedNote({ ...preprint, releaseDate: null }, 'The Möbius function')
    ).toBe(
      'MergedPreprintTitle {"title":"The Mobius and Nilsequences Conjecture"}'
    );
  });

  it('gives only the year when the title is the same', () => {
    expect(mergedNote(preprint, 'the mobius and nilsequences conjecture')).toBe(
      'MergedPreprintYear {"year":"2008"}'
    );
    expect(
      mergedNote({ ...preprint, releaseDate: undefined }, preprint.title)
    ).toBe('MergedPreprint');
  });
});
