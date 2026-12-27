import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { saveVersions } from 'Store/Actions/versionActions';
import { saveWork, setWorkValue } from 'Store/Actions/workActions';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createWorkSelector from 'Store/Selectors/createWorkSelector';
import selectSettings from 'Store/Selectors/selectSettings';
import { homeOptions } from 'Work/workAuthors';
import EditWorkModalContent from './EditWorkModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.works,
    (state) => state.versions,
    createWorkSelector(),
    createResearcherSelector(),
    (state) => state.researchers.items,
    (workState, versionState, work, researcher, researchers) => {
      const {
        isSaving,
        saveError,
        pendingChanges
      } = workState;

      const {
        isFetching,
        isPopulated,
        error
      } = versionState;

      const workSettings = _.pick(work, [
        'monitored',
        'anyVersionOk',
        'researcherId'
      ]);
      workSettings.versions = versionState.items;

      const settings = selectSettings(workSettings, pendingChanges, saveError);

      return {
        title: work.title,
        researcherName: researcher.researcherName,
        homes: homeOptions(work, researchers),
        workType: work.workType,
        statistics: work.statistics,
        isFetching,
        isPopulated,
        error,
        isSaving,
        saveError,
        item: settings.settings,
        ...settings
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchSetWorkValue: setWorkValue,
  dispatchSaveWork: saveWork,
  dispatchSaveVersions: saveVersions
};

class EditWorkModalContentConnector extends Component {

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
    this.props.dispatchSetWorkValue({ name, value });
  };

  onSavePress = () => {
    this.props.dispatchSaveWork({
      id: this.props.workId
    });
    this.props.dispatchSaveVersions({
      id: this.props.workId
    });
  };

  //
  // Render

  render() {
    return (
      <EditWorkModalContent
        {...this.props}
        onInputChange={this.onInputChange}
        onSavePress={this.onSavePress}
      />
    );
  }
}

EditWorkModalContentConnector.propTypes = {
  workId: PropTypes.number,
  isSaving: PropTypes.bool.isRequired,
  saveError: PropTypes.object,
  dispatchSetWorkValue: PropTypes.func.isRequired,
  dispatchSaveWork: PropTypes.func.isRequired,
  dispatchSaveVersions: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(EditWorkModalContentConnector);
