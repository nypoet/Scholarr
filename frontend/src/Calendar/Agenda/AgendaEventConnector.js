import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createQueueItemSelector from 'Store/Selectors/createQueueItemSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import createWorkMonitoredSelector from 'Store/Selectors/createWorkMonitoredSelector';
import AgendaEvent from './AgendaEvent';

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
        longDateFormat: uiSettings.longDateFormat,
        colorImpairedMode: uiSettings.enableColorImpairedMode
      };
    }
  );
}

export default connect(createMapStateToProps)(AgendaEvent);
