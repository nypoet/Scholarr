/* eslint max-params: 0 */
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import withScrollPosition from 'Components/withScrollPosition';
import { executeCommand } from 'Store/Actions/commandActions';
import { saveResearcherEditor, setResearcherFilter, setResearcherSort, setResearcherTableOption, setResearcherView } from 'Store/Actions/researcherIndexActions';
import scrollPositions from 'Store/scrollPositions';
import createCommandExecutingSelector from 'Store/Selectors/createCommandExecutingSelector';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createResearcherClientSideCollectionItemsSelector from 'Store/Selectors/createResearcherClientSideCollectionItemsSelector';
import ResearcherIndex from './ResearcherIndex';

function createMapStateToProps() {
  return createSelector(
    createResearcherClientSideCollectionItemsSelector('researcherIndex'),
    createCommandExecutingSelector(commandNames.BULK_REFRESH_RESEARCHER),
    createCommandExecutingSelector(commandNames.RSS_SYNC),
    createCommandExecutingSelector(commandNames.RENAME_RESEARCHER),
    createDimensionsSelector(),
    (
      researcher,
      isRefreshingResearcher,
      isRssSyncExecuting,
      isOrganizingResearcher,
      dimensionsState
    ) => {
      return {
        ...researcher,
        isRefreshingResearcher,
        isRssSyncExecuting,
        isOrganizingResearcher,
        isSmallScreen: dimensionsState.isSmallScreen
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onTableOptionChange(payload) {
      dispatch(setResearcherTableOption(payload));
    },

    onSortSelect(sortKey) {
      dispatch(setResearcherSort({ sortKey }));
    },

    onFilterSelect(selectedFilterKey) {
      dispatch(setResearcherFilter({ selectedFilterKey }));
    },

    dispatchSetResearcherView(view) {
      dispatch(setResearcherView({ view }));
    },

    dispatchSaveResearcherEditor(payload) {
      dispatch(saveResearcherEditor(payload));
    },

    onRefreshResearcherPress(items) {
      dispatch(executeCommand({
        name: commandNames.BULK_REFRESH_RESEARCHER,
        researcherIds: items
      }));
    },

    onRssSyncPress() {
      dispatch(executeCommand({
        name: commandNames.RSS_SYNC
      }));
    }
  };
}

class ResearcherIndexConnector extends Component {

  //
  // Listeners

  onViewSelect = (view) => {
    this.props.dispatchSetResearcherView(view);
  };

  onSaveSelected = (payload) => {
    this.props.dispatchSaveResearcherEditor(payload);
  };

  onScroll = ({ scrollTop }) => {
    scrollPositions.researcherIndex = scrollTop;
  };

  //
  // Render

  render() {
    return (
      <ResearcherIndex
        {...this.props}
        onViewSelect={this.onViewSelect}
        onScroll={this.onScroll}
        onSaveSelected={this.onSaveSelected}
      />
    );
  }
}

ResearcherIndexConnector.propTypes = {
  isSmallScreen: PropTypes.bool.isRequired,
  view: PropTypes.string.isRequired,
  dispatchSetResearcherView: PropTypes.func.isRequired,
  dispatchSaveResearcherEditor: PropTypes.func.isRequired
};

export default withScrollPosition(
  connect(createMapStateToProps, createMapDispatchToProps)(ResearcherIndexConnector),
  'researcherIndex'
);
