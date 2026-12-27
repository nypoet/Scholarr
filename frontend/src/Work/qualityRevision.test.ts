import { describe, expect, it } from '@jest/globals';
import {
  arxivVersion,
  importRevision,
  isProper,
  qualityName,
} from './qualityRevision';

const quality = (id: number, name: string, version = 1, isRepack = false) => ({
  quality: { id, name },
  revision: { version, real: 0, isRepack },
});

describe('quality revision labels (#52)', () => {
  it('shows a preprint with its arXiv version', () => {
    expect(qualityName(quality(5, 'Preprint PDF', 3))).toBe('Preprint PDF v3');
    expect(qualityName(quality(5, 'Preprint PDF'))).toBe('Preprint PDF v1');
    expect(arxivVersion(quality(5, 'Preprint PDF', 2))).toBe(2);
  });

  it('shows no version for a preprint without one (#70)', () => {
    expect(qualityName(quality(5, 'Preprint PDF', 0))).toBe('Preprint PDF');
    expect(arxivVersion(quality(5, 'Preprint PDF', 0))).toBeNull();
    expect(isProper(quality(5, 'Preprint PDF', 0))).toBe(false);
  });

  it('leaves other qualities alone', () => {
    expect(qualityName(quality(7, 'Published version PDF', 2))).toBe(
      'Published version PDF'
    );
    expect(arxivVersion(quality(1, 'PDF (unknown version)'))).toBeNull();
  });

  it('never calls a newer preprint version a proper', () => {
    expect(isProper(quality(5, 'Preprint PDF', 3))).toBe(false);
    expect(isProper(quality(7, 'Published version PDF', 2))).toBe(true);
    expect(isProper(quality(7, 'Published version PDF', 1))).toBe(false);
  });

  it('saves the arXiv version picked in manual import', () => {
    expect(importRevision(5, false, '4', false)).toEqual({
      version: 4,
      real: 0,
    });
    expect(importRevision(5, true, '', false)).toEqual({ version: 0, real: 0 });
    expect(importRevision(5, false, 0, true)).toEqual({ version: 0, real: 1 });
    expect(importRevision(5, false, '1', false)).toEqual({
      version: 1,
      real: 0,
    });
    expect(importRevision(7, true, 4, false)).toEqual({ version: 2, real: 0 });
    expect(importRevision(1, false, null, false)).toEqual({
      version: 1,
      real: 0,
    });
  });
});
