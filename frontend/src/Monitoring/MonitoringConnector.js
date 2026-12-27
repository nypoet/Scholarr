import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { saveMonitoring, setMonitoringFilter, setMonitoringSort } from 'Store/Actions/monitoringActions';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createResearcherClientSideCollectionItemsSelector from 'Store/Selectors/createResearcherClientSideCollectionItemsSelector';
import Monitoring from './Monitoring';

function createWorkFetchStateSelector() {
  return createSelector(
    (state) => state.works.items.length,
    (state) => state.works.isFetching,
    (state) => state.works.isPopulated,
    (length, isFetching, isPopulated) => {
      const workCount = (!isFetching && isPopulated) ? length : 0;
      return {
        workCount,
        isFetching,
        isPopulated
      };
    }
  );
}

function createMapStateToProps() {
  return createSelector(
    createWorkFetchStateSelector(),
    createResearcherClientSideCollectionItemsSelector('monitoring'),
    createDimensionsSelector(),
    (works, researcher, dimensionsState) => {
      const isPopulated = works.isPopulated && researcher.isPopulated;
      const isFetching = researcher.isFetching || works.isFetching;
      return {
        ...researcher,
        isPopulated,
        isFetching,
        workCount: works.workCount,
        isSmallScreen: dimensionsState.isSmallScreen
      };
    }
  );
}

const mapDispatchToProps = {
  setMonitoringSort,
  setMonitoringFilter,
  saveMonitoring
};

class MonitoringConnector extends Component {

  //
  // Listeners

  onSortPress = (sortKey) => {
    this.props.setMonitoringSort({ sortKey });
  };

  onFilterSelect = (selectedFilterKey) => {
    this.props.setMonitoringFilter({ selectedFilterKey });
  };

  onUpdateSelectedPress = (payload) => {
    this.props.saveMonitoring(payload);
  };

  //
  // Render

  render() {
    return (
      <Monitoring
        {...this.props}
        onSortPress={this.onSortPress}
        onFilterSelect={this.onFilterSelect}
        onUpdateSelectedPress={this.onUpdateSelectedPress}
      />
    );
  }
}

MonitoringConnector.propTypes = {
  setMonitoringSort: PropTypes.func.isRequired,
  setMonitoringFilter: PropTypes.func.isRequired,
  saveMonitoring: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(MonitoringConnector);
