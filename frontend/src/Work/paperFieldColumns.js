import { sortDirections } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

// Paper-field columns shared by a researcher's work list and the Works table (#43). Researchers,
// venue and citations show by default; the rest can be turned on in table options. Citations sort
// highest first on the first click.
export const paperFieldNames = ['authors', 'venueName', 'citationCount', 'workType', 'openAccessStatus', 'doi'];

export default function paperFieldColumns() {
  return [
    {
      name: 'authors',
      label: () => translate('WorkAuthors'),
      isSortable: false,
      isVisible: true
    },
    {
      name: 'venueName',
      label: () => translate('Venue'),
      isSortable: true,
      isVisible: true
    },
    {
      name: 'citationCount',
      label: () => translate('Citations'),
      isSortable: true,
      isVisible: true,
      firstSortDirection: sortDirections.DESCENDING
    },
    {
      name: 'workType',
      label: () => translate('Type'),
      isSortable: true,
      isVisible: false
    },
    {
      name: 'openAccessStatus',
      label: () => translate('OpenAccess'),
      isSortable: false,
      isVisible: false
    },
    {
      name: 'doi',
      label: () => translate('DOI'),
      isSortable: false,
      isVisible: false
    }
  ];
}
