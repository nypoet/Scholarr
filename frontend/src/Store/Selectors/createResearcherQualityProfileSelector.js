import { createSelector } from 'reselect';
import createResearcherSelector from './createResearcherSelector';

function createResearcherQualityProfileSelector() {
  return createSelector(
    (state) => state.settings.qualityProfiles.items,
    createResearcherSelector(),
    (qualityProfiles, researcher = {}) => {
      return qualityProfiles.find((profile) => {
        return profile.id === researcher.qualityProfileId;
      });
    }
  );
}

export default createResearcherQualityProfileSelector;
