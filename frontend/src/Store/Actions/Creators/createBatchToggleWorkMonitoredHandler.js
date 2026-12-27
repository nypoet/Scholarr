import createAjaxRequest from 'Utilities/createAjaxRequest';
import getSectionState from 'Utilities/State/getSectionState';
import updateWorks from 'Utilities/Work/updateWorks';

function createBatchToggleWorkMonitoredHandler(section, fetchHandler) {
  return function(getState, payload, dispatch) {
    const {
      workIds,
      monitored
    } = payload;

    const state = getSectionState(getState(), section, true);

    dispatch(updateWorks(section, state.items, workIds, {
      isSaving: true
    }));

    const promise = createAjaxRequest({
      url: '/work/monitor',
      method: 'PUT',
      data: JSON.stringify({ workIds, monitored }),
      dataType: 'json'
    }).request;

    promise.done(() => {
      dispatch(updateWorks(section, state.items, workIds, {
        isSaving: false,
        monitored
      }));

      dispatch(fetchHandler());
    });

    promise.fail(() => {
      dispatch(updateWorks(section, state.items, workIds, {
        isSaving: false
      }));
    });
  };
}

export default createBatchToggleWorkMonitoredHandler;
