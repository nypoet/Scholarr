import { connect } from 'react-redux';
import { setResearcherTableOption } from 'Store/Actions/researcherIndexActions';
import ResearcherIndexHeader from './ResearcherIndexHeader';

function createMapDispatchToProps(dispatch, props) {
  return {
    onTableOptionChange(payload) {
      dispatch(setResearcherTableOption(payload));
    }
  };
}

export default connect(undefined, createMapDispatchToProps)(ResearcherIndexHeader);
