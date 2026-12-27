import { createSelector } from 'reselect';

function createAllResearchersSelector() {
  return createSelector(
    (state) => state.researchers,
    (researcher) => {
      return researcher.items;
    }
  );
}

export default createAllResearchersSelector;
