import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { executeCommand } from 'Store/Actions/commandActions';
import createCommandsSelector from 'Store/Selectors/createCommandsSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import { isCommandExecuting } from 'Utilities/Command';
import WorkSearchCell from './WorkSearchCell';

function createMapStateToProps() {
  return createSelector(
    (state, { workId }) => workId,
    createResearcherSelector(),
    createCommandsSelector(),
    (workId, researcher, commands) => {
      const isSearching = commands.some((command) => {
        const workSearch = command.name === commandNames.WORK_SEARCH;

        if (!workSearch) {
          return false;
        }

        return (
          isCommandExecuting(command) &&
          command.body.workIds.indexOf(workId) > -1
        );
      });

      return {
        researcherMonitored: researcher.monitored,
        isSearching
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onSearchPress(name, path) {
      dispatch(executeCommand({
        name: commandNames.WORK_SEARCH,
        workIds: [props.workId]
      }));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(WorkSearchCell);
