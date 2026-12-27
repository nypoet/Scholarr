import translate from 'Utilities/String/translate';
import { WorkAuthor } from './workAuthors';

// The card drawn for a paper, which has no cover picture (#120). Settings > UI chooses the design.

export type PaperCardDesign = 'firstPage' | 'journalCover' | 'plainDark';

export const defaultDesign: PaperCardDesign = 'firstPage';

export function paperCardDesignOptions(): {
  key: PaperCardDesign;
  value: string;
}[] {
  return [
    { key: 'firstPage', value: translate('PaperCardFirstPage') },
    { key: 'journalCover', value: translate('PaperCardJournalCover') },
    { key: 'plainDark', value: translate('PaperCardPlainDark') },
  ];
}

// What there is room for at a width in pixels
export function cardContent(width: number): 'full' | 'title' | 'design' {
  if (width >= 110) {
    return 'full';
  }

  return width >= 60 ? 'title' : 'design';
}

// Title size in em; the card's em is a 16th of its width
export function titleSize(title: string): number {
  const sizes: [number, number][] = [
    [45, 1.7],
    [75, 1.5],
    [115, 1.3],
    [160, 1.15],
    [230, 1],
  ];

  return sizes.find(([length]) => title.length < length)?.[1] ?? 0.8;
}

// Every colour has the same lightness and strength, so none clash and white text is readable on
// all of them. The venue's name decides only the hue, so a venue always has the same colour.
export function venueColor(venueName?: string | null): string {
  if (!venueName) {
    return 'oklch(0.42 0.01 250)';
  }

  let hash = 0;

  for (const char of venueName.trim().toLowerCase()) {
    hash = (hash * 31 + (char.codePointAt(0) ?? 0)) % 1000003;
  }

  return `oklch(0.42 0.062 ${hash % 360})`;
}

// Up to three names, otherwise two and how many more
export function cardAuthors(
  authors?: WorkAuthor[] | null,
  isTruncated = false
): string {
  const names = (authors ?? []).map(({ name }) => name);

  if (names.length <= 3 && !isTruncated) {
    return names.join(', ');
  }

  const first = names.slice(0, 2).join(', ');

  // The full count is not known when the list was cut off
  return isTruncated
    ? `${first} et al.`
    : translate('PaperCardAuthorsMore', {
        names: first,
        count: names.length - 2,
      });
}
