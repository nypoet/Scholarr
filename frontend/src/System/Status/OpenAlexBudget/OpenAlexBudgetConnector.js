import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { fetchOpenAlexBudget } from 'Store/Actions/systemActions';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import OpenAlexBudget from './OpenAlexBudget';

function createMapStateToProps() {
  return createSelector(
    (state) => state.system.openAlexBudget,
    createUISettingsSelector(),
    (openAlexBudget, uiSettings) => {
      return {
        isFetching: openAlexBudget.isFetching,
        isPopulated: openAlexBudget.isPopulated,
        budget: openAlexBudget.item,
        timeFormat: uiSettings.timeFormat
      };
    }
  );
}

const mapDispatchToProps = {
  fetchOpenAlexBudget
};

class OpenAlexBudgetConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    this.props.fetchOpenAlexBudget();
  }

  //
  // Render

  render() {
    return (
      <OpenAlexBudget
        {...this.props}
      />
    );
  }
}

OpenAlexBudgetConnector.propTypes = {
  fetchOpenAlexBudget: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(OpenAlexBudgetConnector);
