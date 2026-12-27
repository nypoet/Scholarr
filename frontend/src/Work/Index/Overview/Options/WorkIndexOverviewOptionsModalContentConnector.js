import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setWorkOverviewOption } from 'Store/Actions/workIndexActions';
import WorkIndexOverviewOptionsModalContent from './WorkIndexOverviewOptionsModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.workIndex,
    (workIndex) => {
      return workIndex.overviewOptions;
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onChangeOverviewOption(payload) {
      dispatch(setWorkOverviewOption(payload));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(WorkIndexOverviewOptionsModalContent);
