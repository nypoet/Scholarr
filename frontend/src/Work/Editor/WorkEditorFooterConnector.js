import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { executeCommand } from 'Store/Actions/commandActions';
import createCommandExecutingSelector from 'Store/Selectors/createCommandExecutingSelector';
import { moveOptions } from './moveWorks';
import WorkEditorFooter from './WorkEditorFooter';

function createMapStateToProps() {
  return createSelector(
    (state, { workIds }) => workIds,
    (state) => state.works.items,
    (state) => state.researchers.items,
    createCommandExecutingSelector(commandNames.MOVE_WORKS),
    (workIds, allWorks, researchers, isMoving) => {
      const selected = new Set(workIds);
      const works = allWorks.filter(({ id }) => selected.has(id));

      return {
        works,
        researchers,
        homes: moveOptions(works, researchers),
        isMoving
      };
    }
  );
}

const mapDispatchToProps = {
  executeCommand
};

export default connect(createMapStateToProps, mapDispatchToProps)(WorkEditorFooter);
