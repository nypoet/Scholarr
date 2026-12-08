import translate from 'Utilities/String/translate';

// Display rules for a work's paper fields (docs/metadata-mapping.md): DOI and arXiv links,
// readable work types, open-access status and citation counts

// OpenAlex work type -> translation key; types not listed show OpenAlex's code
const workTypeKeys: Record<string, string> = {
  article: 'WorkTypeArticle',
  'conference-paper': 'WorkTypeConferencePaper',
  preprint: 'WorkTypePreprint',
  review: 'WorkTypeReview',
  book: 'WorkTypeBook',
  'book-chapter': 'WorkTypeBookChapter',
  dataset: 'WorkTypeDataset',
  dissertation: 'WorkTypeDissertation',
  report: 'WorkTypeReport',
  editorial: 'WorkTypeEditorial',
  letter: 'WorkTypeLetter',
  erratum: 'WorkTypeErratum',
  retraction: 'WorkTypeRetraction',
  paratext: 'WorkTypeParatext',
  'peer-review': 'WorkTypePeerReview',
  standard: 'WorkTypeStandard',
  'supplementary-materials': 'WorkTypeSupplementaryMaterials',
  grant: 'WorkTypeGrant',
  other: 'WorkTypeOther',
};

export type OpenAccessStatus =
  | 'gold'
  | 'diamond'
  | 'green'
  | 'hybrid'
  | 'bronze'
  | 'closed';

const openAccessKeys: Record<OpenAccessStatus, string> = {
  gold: 'OpenAccessGold',
  diamond: 'OpenAccessDiamond',
  green: 'OpenAccessGreen',
  hybrid: 'OpenAccessHybrid',
  bronze: 'OpenAccessBronze',
  closed: 'ClosedAccess',
};

export function doiUrl(doi?: string | null): string | null {
  return doi ? `https://doi.org/${doi}` : null;
}

export function arxivUrl(arxivId?: string | null): string | null {
  return arxivId ? `https://arxiv.org/abs/${arxivId}` : null;
}

export function workTypeName(workType?: string | null): string | null {
  if (!workType) {
    return null;
  }

  const key = workTypeKeys[workType];

  return key ? translate(key) : workType;
}

// null when the status is missing or not one OpenAlex defines, so no label is shown
export function openAccess(
  status?: string | null
): { status: OpenAccessStatus; label: string } | null {
  if (!status || !(status in openAccessKeys)) {
    return null;
  }

  const known = status as OpenAccessStatus;

  return { status: known, label: translate(openAccessKeys[known]) };
}

export function citationCount(count?: number | null): string {
  const value = count ?? 0;

  return translate(value === 1 ? 'CitationCountOne' : 'CitationCountMany', {
    count: value.toLocaleString(),
  });
}
