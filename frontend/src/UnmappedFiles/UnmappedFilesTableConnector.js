import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import withCurrentPage from 'Components/withCurrentPage';
import { executeCommand } from 'Store/Actions/commandActions';
import { deleteWorkFile, deleteWorkFiles, fetchWorkFiles, setWorkFilesSort, setWorkFilesTableOption } from 'Store/Actions/workFileActions';
import createClientSideCollectionSelector from 'Store/Selectors/createClientSideCollectionSelector';
import createCommandExecutingSelector from 'Store/Selectors/createCommandExecutingSelector';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import { registerPagePopulator, unregisterPagePopulator } from 'Utilities/pagePopulator';
import UnmappedFilesTable from './UnmappedFilesTable';

function createMapStateToProps() {
  return createSelector(
    createClientSideCollectionSelector('workFiles'),
    createCommandExecutingSelector(commandNames.RESCAN_FOLDERS),
    createDimensionsSelector(),
    (
      workFiles,
      isScanningFolders,
      dimensionsState
    ) => {
      // workFiles could pick up mapped entries via signalR so filter again here
      const {
        items,
        ...otherProps
      } = workFiles;

      const unmappedFiles = _.filter(items, { workId: 0 });

      return {
        items: unmappedFiles,
        ...otherProps,
        isScanningFolders,
        isSmallScreen: dimensionsState.isSmallScreen
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onTableOptionChange(payload) {
      dispatch(setWorkFilesTableOption(payload));
    },

    onSortPress(sortKey) {
      dispatch(setWorkFilesSort({ sortKey }));
    },

    fetchUnmappedFiles() {
      dispatch(fetchWorkFiles({ unmapped: true }));
    },

    deleteUnmappedFile(id) {
      dispatch(deleteWorkFile({ id }));
    },

    deleteUnmappedFiles(workFileIds) {
      dispatch(deleteWorkFiles({ workFileIds }));
    },

    onAddMissingResearchersPress() {
      dispatch(executeCommand({
        name: commandNames.RESCAN_FOLDERS,
        addNewResearchers: true,
        filter: 'matched'
      }));
    }
  };
}

class UnmappedFilesTableConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    registerPagePopulator(this.repopulate, ['workFileUpdated']);

    this.repopulate();
  }

  componentWillUnmount() {
    unregisterPagePopulator(this.repopulate);
  }

  //
  // Control

  repopulate = () => {
    this.props.fetchUnmappedFiles();
  };

  //
  // Render

  render() {
    return (
      <UnmappedFilesTable
        {...this.props}
      />
    );
  }
}

UnmappedFilesTableConnector.propTypes = {
  isSmallScreen: PropTypes.bool.isRequired,
  onSortPress: PropTypes.func.isRequired,
  onTableOptionChange: PropTypes.func.isRequired,
  fetchUnmappedFiles: PropTypes.func.isRequired,
  deleteUnmappedFile: PropTypes.func.isRequired,
  deleteUnmappedFiles: PropTypes.func.isRequired
};

export default withCurrentPage(
  connect(createMapStateToProps, createMapDispatchToProps)(UnmappedFilesTableConnector)
);
