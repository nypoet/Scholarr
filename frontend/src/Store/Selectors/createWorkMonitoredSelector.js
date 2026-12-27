import { createSelector } from 'reselect';
import { hasMonitoredResearcher } from 'Work/workAuthors';
import createResearcherSelector from './createResearcherSelector';

const selectMonitoredIds = createSelector(
  (state) => state.researchers.items,
  (items) => new Set(items.filter((a) => a.monitored).map((a) => a.foreignResearcherId))
);

// Whether any library researcher of the work in the props (researcherId, researchers) is monitored
function createWorkMonitoredSelector() {
  return createSelector(
    (state, { researchers }) => researchers,
    createResearcherSelector(),
    selectMonitoredIds,
    hasMonitoredResearcher
  );
}

export default createWorkMonitoredSelector;
