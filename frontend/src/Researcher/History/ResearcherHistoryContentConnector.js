import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { clearResearcherHistory, fetchResearcherHistory, researcherHistoryMarkAsFailed } from 'Store/Actions/researcherHistoryActions';

function createMapStateToProps() {
  return createSelector(
    (state) => state.researcherHistory,
    (researcherHistory) => {
      return researcherHistory;
    }
  );
}

const mapDispatchToProps = {
  fetchResearcherHistory,
  clearResearcherHistory,
  researcherHistoryMarkAsFailed
};

class ResearcherHistoryContentConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    const {
      researcherId,
      workId
    } = this.props;

    this.props.fetchResearcherHistory({
      researcherId,
      workId
    });
  }

  componentWillUnmount() {
    this.props.clearResearcherHistory();
  }

  //
  // Listeners

  onMarkAsFailedPress = (historyId) => {
    const {
      researcherId,
      workId
    } = this.props;

    this.props.researcherHistoryMarkAsFailed({
      historyId,
      researcherId,
      workId
    });
  };

  //
  // Render

  render() {
    const {
      component: ViewComponent,
      ...otherProps
    } = this.props;

    return (
      <ViewComponent
        {...otherProps}
        onMarkAsFailedPress={this.onMarkAsFailedPress}
      />
    );
  }
}

ResearcherHistoryContentConnector.propTypes = {
  component: PropTypes.elementType.isRequired,
  researcherId: PropTypes.number.isRequired,
  workId: PropTypes.number,
  fetchResearcherHistory: PropTypes.func.isRequired,
  clearResearcherHistory: PropTypes.func.isRequired,
  researcherHistoryMarkAsFailed: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(ResearcherHistoryContentConnector);
