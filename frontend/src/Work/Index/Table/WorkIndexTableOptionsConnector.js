import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import WorkIndexTableOptions from './WorkIndexTableOptions';

function createMapStateToProps() {
  return createSelector(
    (state) => state.workIndex.tableOptions,
    (tableOptions) => {
      return tableOptions;
    }
  );
}

export default connect(createMapStateToProps)(WorkIndexTableOptions);
