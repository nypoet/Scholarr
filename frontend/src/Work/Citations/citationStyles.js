const STORAGE_KEY = 'scholarr_citation_style';

const files = {
  apa: () => import('./csl/apa.csl'),
  mla: () => import('./csl/modern-language-association.csl'),
  chicagoAuthorDate: () => import('./csl/chicago-author-date.csl'),
  chicagoNotes: () => import('./csl/chicago-notes-bibliography.csl'),
  ieee: () => import('./csl/ieee.csl')
};

export const citationStyles = [
  { key: 'apa', value: 'APA 7' },
  { key: 'mla', value: 'MLA 9' },
  { key: 'chicagoAuthorDate', value: 'Chicago (author-date)' },
  { key: 'chicagoNotes', value: 'Chicago (notes)' },
  { key: 'ieee', value: 'IEEE' }
];

export function getSavedStyle() {
  const saved = window.localStorage.getItem(STORAGE_KEY);

  return citationStyles.some(({ key }) => key === saved) ? saved : 'apa';
}

export function saveStyle(key) {
  window.localStorage.setItem(STORAGE_KEY, key);
}

// Citeproc and its files are large, so they load only when somebody cites a paper
export async function loadStyle(key) {
  const [citeproc, locale, style] = await Promise.all([
    import('citeproc'),
    import('./csl/locales-en-US.xml'),
    files[key]()
  ]);

  return { CSL: citeproc.default, locale: locale.default, style: style.default };
}
