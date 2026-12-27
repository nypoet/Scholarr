import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { addWork, setWorkAddDefault } from 'Store/Actions/searchActions';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createSystemStatusSelector from 'Store/Selectors/createSystemStatusSelector';
import selectSettings from 'Store/Selectors/selectSettings';
import AddNewWorkModalContent from './AddNewWorkModalContent';

function createMapStateToProps() {
  return createSelector(
    (state, { isExistingResearcher }) => isExistingResearcher,
    (state) => state.search,
    (state) => state.settings.metadataProfiles,
    createDimensionsSelector(),
    createSystemStatusSelector(),
    (isExistingResearcher, searchState, metadataProfiles, dimensions, systemStatus) => {
      const {
        isAdding,
        addError,
        workDefaults
      } = searchState;

      const {
        settings,
        validationErrors,
        validationWarnings
      } = selectSettings(workDefaults, {}, addError);

      return {
        isAdding,
        addError,
        showMetadataProfile: true,
        isSmallScreen: dimensions.isSmallScreen,
        validationErrors,
        validationWarnings,
        isWindows: systemStatus.isWindows,
        ...settings
      };
    }
  );
}

const mapDispatchToProps = {
  setWorkAddDefault,
  addWork
};

class AddNewWorkModalContentConnector extends Component {

  //
  // Listeners

  onInputChange = ({ name, value }) => {
    this.props.setWorkAddDefault({ [name]: value });
  };

  onAddWorkPress = (searchForNewWork) => {
    const {
      foreignWorkId,
      rootFolderPath,
      monitor,
      monitorNewItems,
      qualityProfileId,
      metadataProfileId,
      tags
    } = this.props;

    this.props.addWork({
      foreignWorkId,
      rootFolderPath: rootFolderPath.value,
      monitor: monitor.value,
      monitorNewItems: monitorNewItems.value,
      qualityProfileId: qualityProfileId.value,
      metadataProfileId: metadataProfileId.value,
      tags: tags.value,
      searchForNewWork
    });
  };

  //
  // Render

  render() {
    return (
      <AddNewWorkModalContent
        {...this.props}
        onInputChange={this.onInputChange}
        onAddWorkPress={this.onAddWorkPress}
      />
    );
  }
}

AddNewWorkModalContentConnector.propTypes = {
  isExistingResearcher: PropTypes.bool.isRequired,
  foreignWorkId: PropTypes.string.isRequired,
  rootFolderPath: PropTypes.object,
  monitor: PropTypes.object.isRequired,
  monitorNewItems: PropTypes.object.isRequired,
  qualityProfileId: PropTypes.object,
  metadataProfileId: PropTypes.object,
  tags: PropTypes.object.isRequired,
  onModalClose: PropTypes.func.isRequired,
  setWorkAddDefault: PropTypes.func.isRequired,
  addWork: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(AddNewWorkModalContentConnector);
