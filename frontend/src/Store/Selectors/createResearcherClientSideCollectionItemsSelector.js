import { createSelector, createSelectorCreator, defaultMemoize } from 'reselect';
import hasDifferentItemsOrOrder from 'Utilities/Object/hasDifferentItemsOrOrder';
import createClientSideCollectionSelector from './createClientSideCollectionSelector';

function createUnoptimizedSelector(uiSection) {
  return createSelector(
    createClientSideCollectionSelector('researchers', uiSection),
    (researchers) => {
      const items = researchers.items.map((s) => {
        const {
          id,
          sortName,
          sortNameLastFirst
        } = s;

        return {
          id,
          sortName,
          sortNameLastFirst
        };
      });

      return {
        ...researchers,
        items
      };
    }
  );
}

function researcherListEqual(a, b) {
  return hasDifferentItemsOrOrder(a, b);
}

const createResearcherEqualSelector = createSelectorCreator(
  defaultMemoize,
  researcherListEqual
);

function createResearcherClientSideCollectionItemsSelector(uiSection) {
  return createResearcherEqualSelector(
    createUnoptimizedSelector(uiSection),
    (researcher) => researcher
  );
}

export default createResearcherClientSideCollectionItemsSelector;
