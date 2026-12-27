import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import SelectVersionRow from './SelectVersionRow';

function createMapStateToProps() {
  return createSelector(
    (state, { id }) => id,
    (state) => state.versions,
    (id, versionState) => {
      const versions = versionState.items.filter((e) => e.workId === id);
      return { versions };
    }
  );
}

class SelectVersionRowConnector extends Component {
  render() {
    return (
      <SelectVersionRow
        {...this.props}
      />
    );
  }
}

SelectVersionRowConnector.PropTypes = {
  versions: PropTypes.arrayOf(PropTypes.object).isRequired
};

export default connect(createMapStateToProps)(SelectVersionRowConnector);
