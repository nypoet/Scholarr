import { createSelector } from 'reselect';
import AppState from 'App/State/AppState';
import Researcher from 'Researcher/Researcher';

function createMultiResearchersSelector(researcherIds: number[]) {
  return createSelector(
    (state: AppState) => state.researchers.itemMap,
    (state: AppState) => state.researchers.items,
    (itemMap, allResearchers) => {
      return researcherIds.reduce((acc: Researcher[], researcherId) => {
        const researcher = allResearchers[itemMap[researcherId]];

        if (researcher) {
          acc.push(researcher);
        }

        return acc;
      }, []);
    }
  );
}

export default createMultiResearchersSelector;
