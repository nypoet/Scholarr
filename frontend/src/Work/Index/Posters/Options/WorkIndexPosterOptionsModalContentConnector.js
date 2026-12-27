import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setWorkPosterOption } from 'Store/Actions/workIndexActions';
import WorkIndexPosterOptionsModalContent from './WorkIndexPosterOptionsModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.workIndex,
    (workIndex) => {
      return workIndex.posterOptions;
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onChangePosterOption(payload) {
      dispatch(setWorkPosterOption(payload));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(WorkIndexPosterOptionsModalContent);
