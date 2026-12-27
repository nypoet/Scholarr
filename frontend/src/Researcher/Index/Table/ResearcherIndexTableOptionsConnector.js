import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import ResearcherIndexTableOptions from './ResearcherIndexTableOptions';

function createMapStateToProps() {
  return createSelector(
    (state) => state.researcherIndex.tableOptions,
    (tableOptions) => {
      return tableOptions;
    }
  );
}

export default connect(createMapStateToProps)(ResearcherIndexTableOptions);
