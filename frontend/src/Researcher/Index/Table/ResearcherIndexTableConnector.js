import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setResearcherSort } from 'Store/Actions/researcherIndexActions';
import ResearcherIndexTable from './ResearcherIndexTable';

function createMapStateToProps() {
  return createSelector(
    (state) => state.app.dimensions,
    (state) => state.researcherIndex.tableOptions,
    (state) => state.researcherIndex.columns,
    (dimensions, tableOptions, columns) => {
      return {
        isSmallScreen: dimensions.isSmallScreen,
        showBanners: tableOptions.showBanners,
        showTitle: tableOptions.showTitle,
        columns
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onSortPress(sortKey) {
      dispatch(setResearcherSort({ sortKey }));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(ResearcherIndexTable);
