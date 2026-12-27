import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { toggleWorksMonitored } from 'Store/Actions/workActions';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import createWorkSelector from 'Store/Selectors/createWorkSelector';
import paperAbstract from 'Work/paperAbstract';
import WorkDetailsHeader from './WorkDetailsHeader';

const selectOverview = createSelector(
  (state) => state.versions,
  (versions) => paperAbstract(versions.items)
);

function createMapStateToProps() {
  return createSelector(
    createWorkSelector(),
    selectOverview,
    createUISettingsSelector(),
    createDimensionsSelector(),
    (work, overview, uiSettings, dimensions) => {

      return {
        ...work,
        overview,
        shortDateFormat: uiSettings.shortDateFormat,
        isSmallScreen: dimensions.isSmallScreen
      };
    }
  );
}

const mapDispatchToProps = {
  toggleWorksMonitored
};

class WorkDetailsHeaderConnector extends Component {

  //
  // Listeners

  onMonitorTogglePress = (monitored) => {
    this.props.toggleWorksMonitored({
      workIds: [this.props.workId],
      monitored
    });
  };

  //
  // Render

  render() {
    return (
      <WorkDetailsHeader
        {...this.props}
        onMonitorTogglePress={this.onMonitorTogglePress}
      />
    );
  }
}

WorkDetailsHeaderConnector.propTypes = {
  workId: PropTypes.number,
  toggleWorksMonitored: PropTypes.func.isRequired,
  researcher: PropTypes.object
};

export default connect(createMapStateToProps, mapDispatchToProps)(WorkDetailsHeaderConnector);
