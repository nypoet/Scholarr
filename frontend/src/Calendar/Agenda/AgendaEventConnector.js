import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createAuthorSelector from 'Store/Selectors/createAuthorSelector';
import createQueueItemSelector from 'Store/Selectors/createQueueItemSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import createWorkMonitoredSelector from 'Store/Selectors/createWorkMonitoredSelector';
import AgendaEvent from './AgendaEvent';

function createMapStateToProps() {
  return createSelector(
    createAuthorSelector(),
    createWorkMonitoredSelector(),
    createQueueItemSelector(),
    createUISettingsSelector(),
    (author, authorMonitored, queueItem, uiSettings) => {
      return {
        author,
        authorMonitored,
        queueItem,
        timeFormat: uiSettings.timeFormat,
        longDateFormat: uiSettings.longDateFormat,
        colorImpairedMode: uiSettings.enableColorImpairedMode
      };
    }
  );
}

export default connect(createMapStateToProps)(AgendaEvent);
