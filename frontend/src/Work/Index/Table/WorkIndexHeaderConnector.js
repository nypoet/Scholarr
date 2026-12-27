import { connect } from 'react-redux';
import { setWorkTableOption } from 'Store/Actions/workIndexActions';
import WorkIndexHeader from './WorkIndexHeader';

function createMapDispatchToProps(dispatch, props) {
  return {
    onTableOptionChange(payload) {
      dispatch(setWorkTableOption(payload));
    }
  };
}

export default connect(undefined, createMapDispatchToProps)(WorkIndexHeader);
