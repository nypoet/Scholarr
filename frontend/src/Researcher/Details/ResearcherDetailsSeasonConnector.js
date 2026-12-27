/* eslint max-params: 0 */
import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { executeCommand } from 'Store/Actions/commandActions';
import { setResearcherDetailsId, setResearcherDetailsSort } from 'Store/Actions/researcherDetailsActions';
import { setWorksTableOption, toggleWorksMonitored } from 'Store/Actions/workActions';
import createClientSideCollectionSelector from 'Store/Selectors/createClientSideCollectionSelector';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import ResearcherDetailsSeason from './ResearcherDetailsSeason';

function createMapStateToProps() {
  return createSelector(
    createClientSideCollectionSelector('works', 'researcherDetails'),
    createResearcherSelector(),
    createDimensionsSelector(),
    createUISettingsSelector(),
    (works, researcher, dimensions, uiSettings) => {

      const worksInGroup = works.items;

      let sortDir = 'asc';

      if (works.sortDirection === 'descending') {
        sortDir = 'desc';
      }

      const sortedWorks = _.orderBy(worksInGroup, works.sortKey, sortDir);

      return {
        items: sortedWorks,
        columns: works.columns,
        sortKey: works.sortKey,
        sortDirection: works.sortDirection,
        researcherMonitored: researcher.monitored,
        isSmallScreen: dimensions.isSmallScreen,
        uiSettings
      };
    }
  );
}

const mapDispatchToProps = {
  setResearcherDetailsId,
  setResearcherDetailsSort,
  toggleWorksMonitored,
  setWorksTableOption,
  executeCommand
};

class ResearcherDetailsSeasonConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    this.props.setResearcherDetailsId({ researcherId: this.props.researcherId });
  }

  //
  // Listeners

  onTableOptionChange = (payload) => {
    this.props.setWorksTableOption(payload);
  };

  onSortPress = (sortKey) => {
    this.props.setResearcherDetailsSort({ sortKey });
  };

  onMonitorWorkPress = (workIds, monitored) => {
    this.props.toggleWorksMonitored({
      workIds,
      monitored
    });
  };

  //
  // Render

  render() {
    return (
      <ResearcherDetailsSeason
        {...this.props}
        onSortPress={this.onSortPress}
        onTableOptionChange={this.onTableOptionChange}
        onMonitorWorkPress={this.onMonitorWorkPress}
      />
    );
  }
}

ResearcherDetailsSeasonConnector.propTypes = {
  researcherId: PropTypes.number.isRequired,
  toggleWorksMonitored: PropTypes.func.isRequired,
  setWorksTableOption: PropTypes.func.isRequired,
  setResearcherDetailsId: PropTypes.func.isRequired,
  setResearcherDetailsSort: PropTypes.func.isRequired,
  executeCommand: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(ResearcherDetailsSeasonConnector);
