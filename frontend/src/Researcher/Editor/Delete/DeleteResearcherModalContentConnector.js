import _ from 'lodash';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { handovers, totalOwnFiles } from 'Researcher/Delete/handover';
import { bulkDeleteResearcher } from 'Store/Actions/researcherIndexActions';
import createAllResearcherSelector from 'Store/Selectors/createAllResearchersSelector';
import DeleteResearcherModalContent from './DeleteResearcherModalContent';

function createMapStateToProps() {
  return createSelector(
    (state, { researcherIds }) => researcherIds,
    createAllResearcherSelector(),
    (state) => state.works.items,
    (researcherIds, allResearchers, works) => {
      const selectedResearcher = _.intersectionWith(allResearchers, researcherIds, (s, id) => {
        return s.id === id;
      });

      const sortedResearcher = _.orderBy(selectedResearcher, 'sortName');
      const researcher = _.map(sortedResearcher, (s) => {
        return {
          researcherName: s.researcherName,
          path: s.path
        };
      });

      return {
        researcher,
        handovers: handovers(works, allResearchers, researcherIds),
        ...totalOwnFiles(selectedResearcher)
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onDeleteSelectedPress(deleteFiles) {
      dispatch(bulkDeleteResearcher({
        researcherIds: props.researcherIds,
        deleteFiles
      }));

      props.onModalClose();
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(DeleteResearcherModalContent);
