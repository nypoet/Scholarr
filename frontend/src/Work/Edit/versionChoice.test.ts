import { describe, expect, it } from '@jest/globals';
import {
  BEST_AVAILABLE,
  ChoiceVersion,
  chooseVersion,
  versionChoice,
  versionOptions,
} from './versionChoice';

const copy = (
  foreignVersionId: string,
  versionType: ChoiceVersion['versionType'],
  publisher: string,
  extra: Partial<ChoiceVersion> = {}
): ChoiceVersion => ({
  id: foreignVersionId.length,
  workId: 792,
  foreignVersionId,
  versionType,
  publisher,
  monitored: false,
  isOpenAccess: true,
  ...extra,
});

const versions = [
  copy('W1:arxiv:1909.01234', 'preprint', 'arXiv', { arxivVersion: 3 }),
  copy('W1:S1', 'published', 'IEEE Access', { monitored: true }),
  copy('W1:S2', 'published', 'Closed Press', { isOpenAccess: false }),
];

const translate = (key: string) => key;

describe('Edit work → Version (#64)', () => {
  it('offers Best available first, then each copy, best version first', () => {
    expect(versionOptions(versions, translate)).toEqual([
      { key: BEST_AVAILABLE, value: 'BestAvailableVersion' },
      {
        key: 'W1:S2',
        value: 'VersionTypePublished, Closed Press (VersionClosed)',
      },
      { key: 'W1:S1', value: 'VersionTypePublished, IEEE Access' },
      { key: 'W1:arxiv:1909.01234', value: 'VersionTypePreprint, arXiv v3' },
    ]);
  });

  it('shows Best available when the work may switch copies', () => {
    expect(versionChoice(true, versions)).toBe(BEST_AVAILABLE);
  });

  it('shows the pinned copy when it may not', () => {
    expect(versionChoice(false, versions)).toBe('W1:S1');
  });

  it('pinning a copy monitors only that copy', () => {
    const { anyVersionOk, versions: chosen } = chooseVersion(
      'W1:arxiv:1909.01234',
      versions
    );

    expect(anyVersionOk).toBe(false);
    expect(
      chosen.filter((v) => v.monitored).map((v) => v.foreignVersionId)
    ).toEqual(['W1:arxiv:1909.01234']);
  });

  it('Best available leaves the monitored copy alone', () => {
    const { anyVersionOk, versions: chosen } = chooseVersion(
      BEST_AVAILABLE,
      versions
    );

    expect(anyVersionOk).toBe(true);
    expect(chosen).toBe(versions);
  });
});
