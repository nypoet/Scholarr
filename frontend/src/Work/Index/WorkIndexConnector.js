/* eslint max-params: 0 */
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import withScrollPosition from 'Components/withScrollPosition';
import { executeCommand } from 'Store/Actions/commandActions';
import { saveWorkEditor, setWorkFilter, setWorkSort, setWorkTableOption, setWorkView } from 'Store/Actions/workIndexActions';
import scrollPositions from 'Store/scrollPositions';
import createCommandExecutingSelector from 'Store/Selectors/createCommandExecutingSelector';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createWorkClientSideCollectionItemsSelector from 'Store/Selectors/createWorkClientSideCollectionItemsSelector';
import WorkIndex from './WorkIndex';

function createMapStateToProps() {
  return createSelector(
    createWorkClientSideCollectionItemsSelector('workIndex'),
    createCommandExecutingSelector(commandNames.BULK_REFRESH_RESEARCHER),
    createCommandExecutingSelector(commandNames.BULK_REFRESH_WORK),
    createCommandExecutingSelector(commandNames.RSS_SYNC),
    createCommandExecutingSelector(commandNames.CUTOFF_UNMET_WORK_SEARCH),
    createCommandExecutingSelector(commandNames.MISSING_WORK_SEARCH),
    createDimensionsSelector(),
    (
      work,
      isRefreshingResearcherCommand,
      isRefreshingWorkCommand,
      isRssSyncExecuting,
      isCutoffWorksSearch,
      isMissingWorksSearch,
      dimensionsState
    ) => {
      const isRefreshingWork = isRefreshingWorkCommand || isRefreshingResearcherCommand;
      return {
        ...work,
        isRefreshingWork,
        isRssSyncExecuting,
        isSearching: isCutoffWorksSearch || isMissingWorksSearch,
        isSmallScreen: dimensionsState.isSmallScreen
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onTableOptionChange(payload) {
      dispatch(setWorkTableOption(payload));
    },

    onSortSelect(sortKey) {
      dispatch(setWorkSort({ sortKey }));
    },

    onFilterSelect(selectedFilterKey) {
      dispatch(setWorkFilter({ selectedFilterKey }));
    },

    dispatchSetWorkView(view) {
      dispatch(setWorkView({ view }));
    },

    dispatchSaveWorkEditor(payload) {
      dispatch(saveWorkEditor(payload));
    },

    onRefreshWorkPress(items) {
      dispatch(executeCommand({
        name: commandNames.BULK_REFRESH_WORK,
        workIds: items
      }));
    },

    onRssSyncPress() {
      dispatch(executeCommand({
        name: commandNames.RSS_SYNC
      }));
    },

    onSearchPress(items) {
      dispatch(executeCommand({
        name: commandNames.WORK_SEARCH,
        workIds: items
      }));
    }
  };
}

class WorkIndexConnector extends Component {

  //
  // Listeners

  onViewSelect = (view) => {
    this.props.dispatchSetWorkView(view);
  };

  onSaveSelected = (payload) => {
    this.props.dispatchSaveWorkEditor(payload);
  };

  onScroll = ({ scrollTop }) => {
    scrollPositions.workIndex = scrollTop;
  };

  //
  // Render

  render() {
    return (
      <WorkIndex
        {...this.props}
        onViewSelect={this.onViewSelect}
        onScroll={this.onScroll}
        onSaveSelected={this.onSaveSelected}
      />
    );
  }
}

WorkIndexConnector.propTypes = {
  isSmallScreen: PropTypes.bool.isRequired,
  view: PropTypes.string.isRequired,
  dispatchSetWorkView: PropTypes.func.isRequired,
  dispatchSaveWorkEditor: PropTypes.func.isRequired
};

export default withScrollPosition(
  connect(createMapStateToProps, createMapDispatchToProps)(WorkIndexConnector),
  'workIndex'
);

