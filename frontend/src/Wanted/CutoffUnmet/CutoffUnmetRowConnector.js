import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import CutoffUnmetRow from './CutoffUnmetRow';

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    (researcher) => {
      return {
        researcher
      };
    }
  );
}

export default connect(createMapStateToProps)(CutoffUnmetRow);
