// Edit work → Version (#64): take the best available copy, or pin one
import {
  sortVersions,
  VersionRow,
  versionTypeKey,
} from 'Work/Details/versionRows';

export const BEST_AVAILABLE = 'bestAvailable';

export interface ChoiceVersion extends VersionRow {
  foreignVersionId: string;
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
    versions[0]?.workId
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
        key: v.foreignVersionId,
        value: v.isOpenAccess
          ? label
          : `${label} (${translate('VersionClosed')})`,
      };
    }),
  ];
}

export function versionChoice(
  anyVersionOk: boolean,
  versions: ChoiceVersion[]
): string {
  const pinned = versions.find((v) => v.monitored);

  return anyVersionOk || !pinned ? BEST_AVAILABLE : pinned.foreignVersionId;
}

// Best available keeps the monitored copy (it follows the imported file); a pin monitors that copy
export function chooseVersion<T extends ChoiceVersion>(
  value: string,
  versions: T[]
): { anyVersionOk: boolean; versions: T[] } {
  if (value === BEST_AVAILABLE) {
    return { anyVersionOk: true, versions };
  }

  return {
    anyVersionOk: false,
    versions: versions.map((v) => ({
      ...v,
      monitored: v.foreignVersionId === value,
    })),
  };
}
