import { filterBuilderTypes, filterTypePredicates, sortDirections } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

// The researcher stats (#59) as columns, sort keys and filters of the researchers list (#119).
// Numbers sort highest first on the first click, and are missing until a researcher's first refresh.

const numbers = [
  { name: 'citationCount', label: () => translate('Citations') },
  { name: 'hIndex', label: () => translate('HIndex') },
  { name: 'i10Index', label: () => translate('I10Index') }
];

const institution = { name: 'disambiguation', label: () => translate('Institution') };

export const researcherStatFields = [...numbers, institution];

export function researcherStatColumns() {
  return [
    ...numbers.map((field) => ({
      ...field,
      isSortable: true,
      isVisible: false,
      firstSortDirection: sortDirections.DESCENDING
    })),
    {
      ...institution,
      isSortable: true,
      isVisible: false
    }
  ];
}

export const researcherStatFilterBuilderProps = [
  ...numbers.map((field) => ({ ...field, type: filterBuilderTypes.NUMBER })),
  { ...institution, type: filterBuilderTypes.STRING }
];

export const researcherStatSortPredicates = {
  disambiguation: (item) => (item.disambiguation ?? '').toLowerCase()
};

export const researcherStatFilterPredicates = {
  disambiguation: (item, value, type) => filterTypePredicates[type](item.disambiguation ?? '', value)
};

numbers.forEach(({ name }) => {
  // Below 0, so researchers without numbers come after those with none
  researcherStatSortPredicates[name] = (item) => item[name] ?? -1;

  // An unknown number is not "less than 10"
  researcherStatFilterPredicates[name] = (item, value, type) => {
    return item[name] != null && filterTypePredicates[type](item[name], value);
  };
});
