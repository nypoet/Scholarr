import { createSelector } from 'reselect';
import createWorkSelector from './createWorkSelector';

function createWorkResearcherSelector() {
  return createSelector(
    createWorkSelector(),
    (state) => state.researchers.itemMap,
    (state) => state.researchers.items,
    (work, researcherMap, allResearchers) => {
      return allResearchers[researcherMap[work.researcherId]];
    }
  );
}

export default createWorkResearcherSelector;
