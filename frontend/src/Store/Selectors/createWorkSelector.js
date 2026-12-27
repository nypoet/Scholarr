import { createSelector } from 'reselect';

function createWorkSelector() {
  return createSelector(
    (state, { workId }) => workId,
    (state) => state.works.itemMap,
    (state) => state.works.items,
    (workId, itemMap, allWorks) => {
      return allWorks[itemMap[workId]];
    }
  );
}

export default createWorkSelector;
