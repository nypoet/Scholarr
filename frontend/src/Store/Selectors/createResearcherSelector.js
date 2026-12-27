import { createSelector } from 'reselect';

function createResearcherSelector() {
  return createSelector(
    (state, { researcherId }) => researcherId,
    (state) => state.researchers.itemMap,
    (state) => state.researchers.items,
    (researcherId, itemMap, allResearchers) => {
      return allResearchers[itemMap[researcherId]];
    }
  );
}

export default createResearcherSelector;
