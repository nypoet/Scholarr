/* eslint max-params: 0 */
import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setCollectionSort, setCollectionTableOption } from 'Store/Actions/collectionActions';
import { executeCommand } from 'Store/Actions/commandActions';
import { toggleWorksMonitored } from 'Store/Actions/workActions';
import createCommandsSelector from 'Store/Selectors/createCommandsSelector';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import ResearcherDetailsCollection from './ResearcherDetailsCollection';

function createMapStateToProps() {
  return createSelector(
    (state, { collectionId }) => collectionId,
    (state) => state.works,
    createResearcherSelector(),
    (state) => state.collections,
    createCommandsSelector(),
    createDimensionsSelector(),
    createUISettingsSelector(),
    (collectionId, works, researcher, collections, commands, dimensions, uiSettings) => {

      const currentCollection = _.find(collections.items, { id: collectionId });

      const workIds = currentCollection.links.map((x) => x.workId);
      const positionMap = currentCollection.links.reduce((acc, curr) => {
        acc[curr.workId] = curr.position;
        return acc;
      }, {});

      const worksInCollection = _.filter(works.items, (work) => workIds.includes(work.id));

      let sortDir = 'asc';

      if (collections.sortDirection === 'descending') {
        sortDir = 'desc';
      }

      let sortedWorks = [];
      if (collections.sortKey === 'position') {
        sortedWorks = worksInCollection.sort((a, b) => {
          const apos = positionMap[a.id] || '';
          const bpos = positionMap[b.id] || '';
          return apos.localeCompare(bpos, undefined, { numeric: true, sensivity: 'base' });
        });
      } else {
        sortedWorks = _.orderBy(worksInCollection, collections.sortKey, sortDir);
      }

      return {
        id: currentCollection.id,
        label: currentCollection.title,
        items: sortedWorks,
        positionMap,
        columns: collections.columns,
        sortKey: collections.sortKey,
        sortDirection: collections.sortDirection,
        researcherMonitored: researcher.monitored,
        isSmallScreen: dimensions.isSmallScreen,
        uiSettings
      };
    }
  );
}

const mapDispatchToProps = {
  toggleWorksMonitored,
  setCollectionTableOption,
  dispatchSetCollectionSort: setCollectionSort,
  executeCommand
};

class ResearcherDetailsSeasonConnector extends Component {

  //
  // Listeners

  onTableOptionChange = (payload) => {
    this.props.setCollectionTableOption(payload);
  };

  onSortPress = (sortKey) => {
    this.props.dispatchSetCollectionSort({ sortKey });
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
      <ResearcherDetailsCollection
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
  setCollectionTableOption: PropTypes.func.isRequired,
  dispatchSetCollectionSort: PropTypes.func.isRequired,
  executeCommand: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(ResearcherDetailsSeasonConnector);
