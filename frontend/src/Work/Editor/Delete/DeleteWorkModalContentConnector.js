import _ from 'lodash';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { bulkDeleteWork } from 'Store/Actions/workIndexActions';
import DeleteWorkModalContent from './DeleteWorkModalContent';

function createMapStateToProps() {
  return createSelector(
    (state, { workIds }) => workIds,
    (state) => state.works.items,
    (state) => state.workFiles.items,
    (workIds, allWorks, allWorkFiles) => {
      const selectedWork = _.intersectionWith(allWorks, workIds, (s, id) => {
        return s.id === id;
      });

      const sortedWork = _.orderBy(selectedWork, 'title');

      const selectedFiles = _.intersectionWith(allWorkFiles, workIds, (s, id) => {
        return s.workId === id;
      });

      const files = _.orderBy(selectedFiles, ['workId', 'path']);

      const work = _.map(sortedWork, (s) => {
        return {
          title: s.title,
          path: s.path
        };
      });

      return {
        work,
        files
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onDeleteSelectedPress(deleteFiles, addImportListExclusion) {
      dispatch(bulkDeleteWork({
        workIds: props.workIds,
        deleteFiles,
        addImportListExclusion
      }));

      props.onModalClose();
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(DeleteWorkModalContent);
