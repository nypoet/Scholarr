import { createSelector } from 'reselect';
import { hasMonitoredResearcher } from 'Book/workAuthors';
import createAuthorSelector from './createAuthorSelector';

const selectMonitoredIds = createSelector(
  (state) => state.authors.items,
  (items) => new Set(items.filter((a) => a.monitored).map((a) => a.foreignAuthorId))
);

// Whether any library researcher of the work in the props (authorId, authors) is monitored
function createWorkMonitoredSelector() {
  return createSelector(
    (state, { authors }) => authors,
    createAuthorSelector(),
    selectMonitoredIds,
    hasMonitoredResearcher
  );
}

export default createWorkMonitoredSelector;
