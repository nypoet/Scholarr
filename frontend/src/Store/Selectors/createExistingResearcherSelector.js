import _ from 'lodash';
import { createSelector } from 'reselect';
import createAllResearchersSelector from './createAllResearchersSelector';

function createExistingResearcherSelector() {
  return createSelector(
    (state, { titleSlug }) => titleSlug,
    createAllResearchersSelector(),
    (titleSlug, researcher) => {
      return _.some(researcher, { titleSlug });
    }
  );
}

export default createExistingResearcherSelector;
