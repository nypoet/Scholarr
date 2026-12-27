import { describe, expect, it } from '@jest/globals';
import migratePosterLines from './migratePosterLines';

const stateWith = (posterOptions) => ({ bookIndex: { posterOptions } });

describe('migratePosterLines', () => {
  it('switches the two lines off once and keeps other choices', () => {
    const state = stateWith({ size: 'small', showTitle: false, showQualityProfile: true, showCitations: true });

    migratePosterLines(state);

    expect(state).toEqual(stateWith({
      size: 'small',
      showTitle: false,
      showQualityProfile: false,
      showCitations: false,
      linesVersion: 2
    }));

    state.bookIndex.posterOptions.showCitations = true;
    migratePosterLines(state);

    expect(state.bookIndex.posterOptions.showCitations).toBe(true);
  });

  it('does nothing in a new browser', () => {
    expect(() => migratePosterLines(null)).not.toThrow();
    expect(() => migratePosterLines({})).not.toThrow();
  });
});
