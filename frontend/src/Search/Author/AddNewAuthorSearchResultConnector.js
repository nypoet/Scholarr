import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createExistingAuthorSelector from 'Store/Selectors/createExistingAuthorSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import AddNewAuthorSearchResult from './AddNewAuthorSearchResult';

function createMapStateToProps() {
  return createSelector(
    createExistingAuthorSelector(),
    createDimensionsSelector(),
    createUISettingsSelector(),
    (isExistingAuthor, dimensions, uiSettings) => {
      return {
        isExistingAuthor,
        isSmallScreen: dimensions.isSmallScreen,
        uiSettings
      };
    }
  );
}

export default connect(createMapStateToProps)(AddNewAuthorSearchResult);
