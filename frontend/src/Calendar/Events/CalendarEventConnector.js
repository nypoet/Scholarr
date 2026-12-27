import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createQueueItemSelector from 'Store/Selectors/createQueueItemSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import createWorkMonitoredSelector from 'Store/Selectors/createWorkMonitoredSelector';
import CalendarEvent from './CalendarEvent';

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    createWorkMonitoredSelector(),
    createQueueItemSelector(),
    createUISettingsSelector(),
    (researcher, researcherMonitored, queueItem, uiSettings) => {
      return {
        researcher,
        researcherMonitored,
        queueItem,
        timeFormat: uiSettings.timeFormat,
        colorImpairedMode: uiSettings.enableColorImpairedMode
      };
    }
  );
}

export default connect(createMapStateToProps)(CalendarEvent);
