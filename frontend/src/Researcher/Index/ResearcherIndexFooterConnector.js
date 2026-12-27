import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createClientSideCollectionSelector from 'Store/Selectors/createClientSideCollectionSelector';
import createDeepEqualSelector from 'Store/Selectors/createDeepEqualSelector';
import ResearcherIndexFooter from './ResearcherIndexFooter';

function createUnoptimizedSelector() {
  return createSelector(
    createClientSideCollectionSelector('researchers', 'researcherIndex'),
    (researchers) => {
      return researchers.items.map((s) => {
        const {
          id,
          monitored,
          status,
          statistics
        } = s;

        return {
          id,
          monitored,
          status,
          statistics
        };
      });
    }
  );
}

function createResearcherSelector() {
  return createDeepEqualSelector(
    createUnoptimizedSelector(),
    (researcher) => researcher
  );
}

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

export default connect(createMapStateToProps)(ResearcherIndexFooter);
