// A preprint's revision is its arXiv version (#52): show "v3", not "Proper"

export const PREPRINT_PDF_ID = 5;

interface QualityLike {
  quality: { id: number; name: string };
  revision: { version?: number; real?: number; isRepack?: boolean };
}

export function isArxivVersion(qualityId: number): boolean {
  return qualityId === PREPRINT_PDF_ID;
}

export function arxivVersion(quality: QualityLike): number | null {
  if (!isArxivVersion(quality.quality.id)) {
    return null;
  }

  return quality.revision.version && quality.revision.version > 0
    ? quality.revision.version
    : 1;
}

// The quality's name, with the arXiv version for a preprint: "Preprint PDF v3"
export function qualityName(quality: QualityLike): string {
  const version = arxivVersion(quality);

  return version ? `${quality.quality.name} v${version}` : quality.quality.name;
}

// Whether to mark the file a proper: never for a preprint, whose revision is its version
export function isProper(quality: QualityLike): boolean {
  return (
    !isArxivVersion(quality.quality.id) &&
    !!quality.revision.version &&
    quality.revision.version > 1
  );
}

// The revision picked in manual import: the arXiv version for a preprint, else proper or not
export function importRevision(
  qualityId: number,
  proper: boolean,
  version: number | string | null,
  real: boolean
) {
  const parsed = parseInt(String(version));
  let revision = proper ? 2 : 1;

  if (isArxivVersion(qualityId)) {
    revision = Number.isNaN(parsed) ? 1 : Math.max(1, parsed);
  }

  return {
    version: revision,
    real: real ? 1 : 0,
  };
}
