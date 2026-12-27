import _ from 'lodash';
import { createSelector } from 'reselect';
import createAllResearchersSelector from './createAllResearchersSelector';

function createProfileInUseSelector(profileProp) {
  return createSelector(
    (state, { id }) => id,
    createAllResearchersSelector(),
    (state) => state.settings.importLists.items,
    (id, researcher, lists) => {
      if (!id) {
        return false;
      }

      if (_.some(researcher, { [profileProp]: id }) || _.some(lists, { [profileProp]: id })) {
        return true;
      }

      return false;
    }
  );
}

export default createProfileInUseSelector;
