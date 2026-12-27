import { createSelector } from 'reselect';
import createResearcherSelector from './createResearcherSelector';

function createResearcherMetadataProfileSelector() {
  return createSelector(
    (state) => state.settings.metadataProfiles.items,
    createResearcherSelector(),
    (metadataProfiles, researcher = {}) => {
      return metadataProfiles.find((profile) => {
        return profile.id === researcher.metadataProfileId;
      });
    }
  );
}

export default createResearcherMetadataProfileSelector;
