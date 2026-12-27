import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { saveResearcher, setResearcherValue } from 'Store/Actions/researcherActions';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import selectSettings from 'Store/Selectors/selectSettings';
import EditResearcherModalContent from './EditResearcherModalContent';

function createIsPathChangingSelector() {
  return createSelector(
    (state) => state.researchers.pendingChanges,
    createResearcherSelector(),
    (pendingChanges, researcher) => {
      const path = pendingChanges.path;

      if (path == null) {
        return false;
      }

      return researcher.path !== path;
    }
  );
}

function createMapStateToProps() {
  return createSelector(
    (state) => state.researchers,
    (state) => state.settings.metadataProfiles,
    createResearcherSelector(),
    createIsPathChangingSelector(),
    (researchersState, metadataProfiles, researcher, isPathChanging) => {
      const {
        isSaving,
        saveError,
        pendingChanges
      } = researchersState;

      const researcherSettings = _.pick(researcher, [
        'monitored',
        'monitorNewItems',
        'listWorks',
        'qualityProfileId',
        'metadataProfileId',
        'path',
        'tags'
      ]);

      const settings = selectSettings(researcherSettings, pendingChanges, saveError);

      return {
        researcherName: researcher.researcherName,
        isSaving,
        saveError,
        isPathChanging,
        originalPath: researcher.path,
        item: settings.settings,
        showMetadataProfile: metadataProfiles.items.length > 1,
        ...settings
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchSetResearcherValue: setResearcherValue,
  dispatchSaveResearcher: saveResearcher
};

class EditResearcherModalContentConnector extends Component {

  //
  // Lifecycle

  componentDidUpdate(prevProps, prevState) {
    if (prevProps.isSaving && !this.props.isSaving && !this.props.saveError) {
      this.props.onModalClose();
    }
  }

  //
  // Listeners

  onInputChange = ({ name, value }) => {
    this.props.dispatchSetResearcherValue({ name, value });
  };

  onSavePress = (moveFiles) => {
    this.props.dispatchSaveResearcher({
      id: this.props.researcherId,
      moveFiles
    });
  };

  //
  // Render

  render() {
    return (
      <EditResearcherModalContent
        {...this.props}
        onInputChange={this.onInputChange}
        onSavePress={this.onSavePress}
        onMoveResearcherPress={this.onMoveResearcherPress}
      />
    );
  }
}

EditResearcherModalContentConnector.propTypes = {
  researcherId: PropTypes.number,
  isSaving: PropTypes.bool.isRequired,
  saveError: PropTypes.object,
  dispatchSetResearcherValue: PropTypes.func.isRequired,
  dispatchSaveResearcher: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(EditResearcherModalContentConnector);
