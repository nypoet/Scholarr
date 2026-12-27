import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createClientSideCollectionSelector from 'Store/Selectors/createClientSideCollectionSelector';
import createDeepEqualSelector from 'Store/Selectors/createDeepEqualSelector';
import WorkIndexFooter from './WorkIndexFooter';

function createUnoptimizedSelector() {
  return createSelector(
    createClientSideCollectionSelector('works', 'workIndex'),
    (works) => {
      return works.items.map((s) => {
        const {
          researcherId,
          monitored,
          status,
          statistics
        } = s;

        return {
          researcherId,
          monitored,
          status,
          statistics
        };
      });
    }
  );
}

function createWorkSelector() {
  return createDeepEqualSelector(
    createUnoptimizedSelector(),
    (work) => work
  );
}

function createMapStateToProps() {
  return createSelector(
    createWorkSelector(),
    (work) => {
      return {
        work
      };
    }
  );
}

export default connect(createMapStateToProps)(WorkIndexFooter);
