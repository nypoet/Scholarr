import { describe, expect, it } from '@jest/globals';
import fs from 'fs';
import path from 'path';
import { sortVersions, VersionRow, versionTypeKey } from './versionRows';

const en: Record<string, string> = JSON.parse(
  fs
    .readFileSync(
      path.join(
        __dirname,
        '../../../../src/NzbDrone.Core/Localization/Core/en.json'
      ),
      'utf8'
    )
    .replace(new RegExp(`^${String.fromCharCode(0xfeff)}`), '')
);

const row = (
  id: number,
  versionType: VersionRow['versionType'],
  publisher: string,
  monitored = false,
  bookId = 805
): VersionRow => ({ id, bookId, versionType, publisher, monitored });

describe('Versions tab (#62)', () => {
  it('lists the monitored copy first, then best version first', () => {
    const sorted = sortVersions(
      [
        row(1, 'preprint', 'arXiv'),
        row(2, 'unknown', 'Lab page'),
        row(3, 'published', 'PubMed'),
        row(4, 'accepted', 'Repository'),
        row(5, 'published', 'Journal of Medical Systems', true),
        row(6, 'published', 'Other work', false, 806),
      ],
      805
    );

    expect(sorted.map((v) => v.id)).toEqual([5, 3, 4, 1, 2]);
  });

  it('names every version type in en.json', () => {
    const keys = [
      undefined,
      'unknown',
      'preprint',
      'accepted',
      'published',
    ].map((t) => versionTypeKey(t as VersionRow['versionType']));

    keys.forEach((key) => expect(en[key]).toBeTruthy());
    expect(keys.map((k) => en[k])).toEqual([
      'Unknown version',
      'Unknown version',
      'Preprint',
      'Accepted manuscript',
      'Published version',
    ]);
  });

  it('has the tab text in en.json', () => {
    [
      'VersionsTotal',
      'NoVersionsFound',
      'VersionHost',
      'VersionLicense',
      'VersionAccess',
      'VersionOpen',
      'VersionClosed',
      'VersionLandingPage',
    ].forEach((key) => expect(en[key]).toBeTruthy());
  });
});
