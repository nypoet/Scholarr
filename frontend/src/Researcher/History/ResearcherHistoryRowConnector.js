import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { fetchHistory, markAsFailed } from 'Store/Actions/historyActions';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createWorkSelector from 'Store/Selectors/createWorkSelector';
import ResearcherHistoryRow from './ResearcherHistoryRow';

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    createWorkSelector(),
    (researcher, work) => {
      return {
        researcher,
        work
      };
    }
  );
}

const mapDispatchToProps = {
  fetchHistory,
  markAsFailed
};

export default connect(createMapStateToProps, mapDispatchToProps)(ResearcherHistoryRow);
