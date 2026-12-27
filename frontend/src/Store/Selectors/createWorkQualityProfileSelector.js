import { createSelector } from 'reselect';
import createWorkResearcherSelector from './createWorkResearcherSelector';

function createWorkQualityProfileSelector() {
  return createSelector(
    (state) => state.settings.qualityProfiles.items,
    createWorkResearcherSelector(),
    (qualityProfiles, researcher) => {
      if (!researcher) {
        return {};
      }

      return qualityProfiles.find((profile) => profile.id === researcher.qualityProfileId);
    }
  );
}

export default createWorkQualityProfileSelector;
