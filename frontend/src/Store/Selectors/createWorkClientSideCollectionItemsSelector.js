import { createSelector, createSelectorCreator, defaultMemoize } from 'reselect';
import hasDifferentItemsOrOrder from 'Utilities/Object/hasDifferentItemsOrOrder';
import createWorksClientSideCollectionSelector from './createWorksClientSideCollectionSelector';

function createUnoptimizedSelector(uiSection) {
  return createSelector(
    createWorksClientSideCollectionSelector(uiSection),
    (works) => {
      const items = works.items.map((s) => {
        const {
          id,
          title,
          researcherTitle
        } = s;

        return {
          id,
          title,
          researcherTitle
        };
      });

      return {
        ...works,
        items
      };
    }
  );
}

function workListEqual(a, b) {
  return hasDifferentItemsOrOrder(a, b);
}

const createWorkEqualSelector = createSelectorCreator(
  defaultMemoize,
  workListEqual
);

function createWorkClientSideCollectionItemsSelector(uiSection) {
  return createWorkEqualSelector(
    createUnoptimizedSelector(uiSection),
    (work) => work
  );
}

export default createWorkClientSideCollectionItemsSelector;
