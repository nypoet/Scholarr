import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { toggleResearcherMonitored } from 'Store/Actions/researcherActions';
import { toggleWorksMonitored } from 'Store/Actions/workActions';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import { isWorkOf } from 'Work/workAuthors';
import MonitoringRow from './MonitoringRow';

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    (state) => state.works.items,
    (researcher, works) => {
      const worksInResearcher = works.filter((work) => isWorkOf(work, researcher));
      const sortedWorks = _.orderBy(worksInResearcher, 'releaseDate', 'desc');

      return {
        ...researcher,
        researcherId: researcher.id,
        researcherName: researcher.researcherName,
        monitored: researcher.monitored,
        status: researcher.status,
        isSaving: researcher.isSaving,
        works: sortedWorks
      };
    }
  );
}

const mapDispatchToProps = {
  toggleResearcherMonitored,
  toggleWorksMonitored
};

class MonitoringRowConnector extends Component {

  //
  // Listeners

  onResearcherMonitoredPress = () => {
    const {
      researcherId,
      monitored
    } = this.props;

    this.props.toggleResearcherMonitored({
      researcherId,
      monitored: !monitored
    });
  };

  onWorkMonitoredPress = (workId, monitored) => {
    const workIds = [workId];
    this.props.toggleWorksMonitored({
      workIds,
      monitored
    });
  };

  //
  // Render

  render() {
    return (
      <MonitoringRow
        {...this.props}
        onResearcherMonitoredPress={this.onResearcherMonitoredPress}
        onWorkMonitoredPress={this.onWorkMonitoredPress}
      />
    );
  }
}

MonitoringRowConnector.propTypes = {
  researcherId: PropTypes.number.isRequired,
  monitored: PropTypes.bool.isRequired,
  toggleResearcherMonitored: PropTypes.func.isRequired,
  toggleWorksMonitored: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(MonitoringRowConnector);
