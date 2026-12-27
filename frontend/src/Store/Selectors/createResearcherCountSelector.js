import { createSelector } from 'reselect';
import createAllResearchersSelector from './createAllResearchersSelector';

function createResearcherCountSelector() {
  return createSelector(
    createAllResearchersSelector(),
    (state) => state.researchers.error,
    (state) => state.researchers.isFetching,
    (state) => state.researchers.isPopulated,
    (researchers, error, isFetching, isPopulated) => {
      return {
        count: researchers.length,
        error,
        isFetching,
        isPopulated
      };
    }
  );
}

export default createResearcherCountSelector;
