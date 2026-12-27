import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setWorkSort } from 'Store/Actions/workIndexActions';
import WorkIndexTable from './WorkIndexTable';

function createMapStateToProps() {
  return createSelector(
    (state) => state.app.dimensions,
    (state) => state.workIndex.tableOptions,
    (state) => state.workIndex.columns,
    (dimensions, tableOptions, columns) => {
      return {
        isSmallScreen: dimensions.isSmallScreen,
        showBanners: tableOptions.showBanners,
        columns
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onSortPress(sortKey) {
      dispatch(setWorkSort({ sortKey }));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(WorkIndexTable);
