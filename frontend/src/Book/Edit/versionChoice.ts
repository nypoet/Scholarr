// Edit work → Version (#64): take the best available copy, or pin one
import {
  sortVersions,
  VersionRow,
  versionTypeKey,
} from 'Book/Details/versionRows';

export const BEST_AVAILABLE = 'bestAvailable';

export interface ChoiceVersion extends VersionRow {
  foreignEditionId: string;
  arxivVersion?: number;
  isOpenAccess?: boolean;
}

export interface VersionOption {
  key: string;
  value: string;
}

// "Best available", then each copy, best version first: "Preprint, arXiv v3"
export function versionOptions(
  versions: ChoiceVersion[],
  translate: (key: string) => string
): VersionOption[] {
  const copies = sortVersions(
    versions.map((v) => ({ ...v, monitored: false })),
    versions[0]?.bookId
  );

  return [
    { key: BEST_AVAILABLE, value: translate('BestAvailableVersion') },
    ...copies.map((v) => {
      const parts = [translate(versionTypeKey(v.versionType))];

      if (v.publisher) {
        parts.push(
          v.arxivVersion ? `${v.publisher} v${v.arxivVersion}` : v.publisher
        );
      }

      const label = parts.join(', ');

      return {
        key: v.foreignEditionId,
        value: v.isOpenAccess
          ? label
          : `${label} (${translate('VersionClosed')})`,
      };
    }),
  ];
}

export function versionChoice(
  anyEditionOk: boolean,
  versions: ChoiceVersion[]
): string {
  const pinned = versions.find((v) => v.monitored);

  return anyEditionOk || !pinned ? BEST_AVAILABLE : pinned.foreignEditionId;
}

// Best available keeps the monitored copy (it follows the imported file); a pin monitors that copy
export function chooseVersion<T extends ChoiceVersion>(
  value: string,
  versions: T[]
): { anyEditionOk: boolean; editions: T[] } {
  if (value === BEST_AVAILABLE) {
    return { anyEditionOk: true, editions: versions };
  }

  return {
    anyEditionOk: false,
    editions: versions.map((v) => ({
      ...v,
      monitored: v.foreignEditionId === value,
    })),
  };
}
