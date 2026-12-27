import { describe, expect, it } from '@jest/globals';
import paperAbstract from './paperAbstract';

describe('paperAbstract', () => {
  it('prefers the shown version', () => {
    expect(
      paperAbstract([
        { monitored: false, overview: 'Preprint' },
        { monitored: true, overview: 'Published' },
      ])
    ).toBe('Published');
  });

  it('falls back to another version', () => {
    expect(
      paperAbstract([
        { monitored: true, overview: ' ' },
        { monitored: false },
        { monitored: false, overview: 'Preprint' },
      ])
    ).toBe('Preprint');
  });

  it('is empty when no version has one', () => {
    expect(paperAbstract([{ monitored: true, overview: '' }])).toBeUndefined();
    expect(paperAbstract([])).toBeUndefined();
  });
});
