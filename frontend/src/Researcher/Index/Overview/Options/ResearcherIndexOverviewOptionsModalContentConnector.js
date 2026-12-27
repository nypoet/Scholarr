import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setResearcherOverviewOption } from 'Store/Actions/researcherIndexActions';
import ResearcherIndexOverviewOptionsModalContent from './ResearcherIndexOverviewOptionsModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.researcherIndex,
    (researcherIndex) => {
      return researcherIndex.overviewOptions;
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onChangeOverviewOption(payload) {
      dispatch(setResearcherOverviewOption(payload));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(ResearcherIndexOverviewOptionsModalContent);
