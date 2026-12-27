import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setResearcherPosterOption } from 'Store/Actions/researcherIndexActions';
import ResearcherIndexPosterOptionsModalContent from './ResearcherIndexPosterOptionsModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.researcherIndex,
    (researcherIndex) => {
      return researcherIndex.posterOptions;
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onChangePosterOption(payload) {
      dispatch(setResearcherPosterOption(payload));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(ResearcherIndexPosterOptionsModalContent);
