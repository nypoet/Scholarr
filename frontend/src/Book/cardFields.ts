import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import { versionTypeKey } from './Details/versionRows';
import { citationCount, doiUrl } from './paperFields';

// The paper fields on the poster and overview cards of the Works page (#51)

export interface CardBook {
  venueName?: string | null;
  releaseDate?: string | null;
  citationCount?: number | null;
  versionType?: Parameters<typeof versionTypeKey>[0];
  doi?: string | null;
}

// The switch for each field, by the column it is sorted by
export const cardFieldSwitches = {
  venueName: 'showVenue',
  citationCount: 'showCitations',
  versionType: 'showVersion',
  doi: 'showDoi',
} as const;

export type CardFieldOptions = Partial<
  Record<(typeof cardFieldSwitches)[keyof typeof cardFieldSwitches], boolean>
>;

export interface CardField {
  name: string;
  text: string;
  title: string;
  icon: object;
  url?: string | null;
}

// A card also shows the field the list is sorted by, even when it is switched off
export function fieldsForCard(
  options: CardFieldOptions,
  sortKey?: string
): CardFieldOptions {
  const shown: CardFieldOptions = {};

  Object.entries(cardFieldSwitches).forEach(([field, name]) => {
    shown[name] = !!options[name] || field === sortKey;
  });

  return shown;
}

function cardFields(book: CardBook, options: CardFieldOptions): CardField[] {
  const { venueName, releaseDate, versionType, doi } = book;
  const fields: CardField[] = [];

  // Dates are sent as 2026-11-26T00:00:00Z; a Date would move January 1 to the year before
  const venue = [venueName, releaseDate?.slice(0, 4)]
    .filter(Boolean)
    .join(', ');

  if (options.showVenue && venue) {
    fields.push({
      name: 'venueName',
      text: venue,
      title: venue,
      icon: icons.BOOK,
    });
  }

  if (options.showCitations) {
    fields.push({
      name: 'citationCount',
      text: citationCount(book.citationCount),
      title: translate('Citations'),
      icon: icons.QUOTE,
    });
  }

  if (options.showVersion && versionType && versionType !== 'unknown') {
    fields.push({
      name: 'versionType',
      text: translate(versionTypeKey(versionType)),
      title: translate('ShowVersionHelpText'),
      icon: icons.FILE,
    });
  }

  if (options.showDoi && doi) {
    fields.push({
      name: 'doi',
      text: doi,
      title: doi,
      icon: icons.EXTERNAL_LINK,
      url: doiUrl(doi),
    });
  }

  return fields;
}

export default cardFields;
