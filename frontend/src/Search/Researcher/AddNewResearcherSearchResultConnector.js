import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createExistingResearcherSelector from 'Store/Selectors/createExistingResearcherSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import AddNewResearcherSearchResult from './AddNewResearcherSearchResult';

function createMapStateToProps() {
  return createSelector(
    createExistingResearcherSelector(),
    createDimensionsSelector(),
    createUISettingsSelector(),
    (isExistingResearcher, dimensions, uiSettings) => {
      return {
        isExistingResearcher,
        isSmallScreen: dimensions.isSmallScreen,
        uiSettings
      };
    }
  );
}

export default connect(createMapStateToProps)(AddNewResearcherSearchResult);
