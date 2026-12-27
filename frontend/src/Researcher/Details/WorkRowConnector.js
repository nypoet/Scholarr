/* eslint max-params: 0 */
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createWorkMonitoredSelector from 'Store/Selectors/createWorkMonitoredSelector';
import WorkRow from './WorkRow';

const selectWorkFiles = createSelector(
  (state) => state.workFiles,
  (workFiles) => {
    const { items } = workFiles;

    return items.reduce((acc, file) => {
      const workId = file.workId;
      if (!acc.hasOwnProperty(workId)) {
        acc[workId] = [];
      }

      acc[workId].push(file);

      return acc;
    }, {});
  }
);

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    createWorkMonitoredSelector(),
    selectWorkFiles,
    (state, { id }) => id,
    (researcher = {}, researcherMonitored, workFiles, workId) => {
      const files = workFiles[workId] ?? [];
      const workFile = files[0];

      return {
        researcherMonitored,
        researcherName: researcher.researcherName,
        workFiles: files,
        indexerFlags: workFile ? workFile.indexerFlags : 0
      };
    }
  );
}
export default connect(createMapStateToProps)(WorkRow);
