// The work page's Versions tab (#62): one row per copy of the work

export type VersionType = 'unknown' | 'preprint' | 'accepted' | 'published';

export interface VersionRow {
  id: number;
  bookId: number;
  versionType?: VersionType;
  publisher?: string;
  monitored: boolean;
}

// The quality ladder's order (docs/design.md): published is best
const RANK: Record<VersionType, number> = {
  published: 3,
  accepted: 2,
  preprint: 1,
  unknown: 0,
};

export function versionTypeKey(type?: VersionType): string {
  switch (type) {
    case 'preprint':
      return 'VersionTypePreprint';
    case 'accepted':
      return 'VersionTypeAccepted';
    case 'published':
      return 'VersionTypePublished';
    default:
      return 'VersionTypeUnknown';
  }
}

// The work's copies: the monitored one first, then best version first, then by host
export function sortVersions<T extends VersionRow>(
  versions: T[],
  bookId: number
): T[] {
  return versions
    .filter((v) => v.bookId === bookId)
    .sort(
      (a, b) =>
        Number(b.monitored) - Number(a.monitored) ||
        RANK[b.versionType ?? 'unknown'] - RANK[a.versionType ?? 'unknown'] ||
        (a.publisher ?? '').localeCompare(b.publisher ?? '')
    );
}
