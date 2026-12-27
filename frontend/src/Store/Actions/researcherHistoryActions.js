import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import { createThunk, handleThunks } from 'Store/thunks';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import { set, update } from './baseActions';
import createHandleActions from './Creators/createHandleActions';

//
// Variables

export const section = 'researcherHistory';

//
// State

export const defaultState = {
  isFetching: false,
  isPopulated: false,
  error: null,
  items: []
};

//
// Actions Types

export const FETCH_RESEARCHER_HISTORY = 'researcherHistory/fetchResearcherHistory';
export const CLEAR_RESEARCHER_HISTORY = 'researcherHistory/clearResearcherHistory';
export const RESEARCHER_HISTORY_MARK_AS_FAILED = 'researcherHistory/researcherHistoryMarkAsFailed';

//
// Action Creators

export const fetchResearcherHistory = createThunk(FETCH_RESEARCHER_HISTORY);
export const clearResearcherHistory = createAction(CLEAR_RESEARCHER_HISTORY);
export const researcherHistoryMarkAsFailed = createThunk(RESEARCHER_HISTORY_MARK_AS_FAILED);

//
// Action Handlers

export const actionHandlers = handleThunks({

  [FETCH_RESEARCHER_HISTORY]: function(getState, payload, dispatch) {
    dispatch(set({ section, isFetching: true }));

    const promise = createAjaxRequest({
      url: '/history/researcher',
      data: payload
    }).request;

    promise.done((data) => {
      dispatch(batchActions([
        update({ section, data }),

        set({
          section,
          isFetching: false,
          isPopulated: true,
          error: null
        })
      ]));
    });

    promise.fail((xhr) => {
      dispatch(set({
        section,
        isFetching: false,
        isPopulated: false,
        error: xhr
      }));
    });
  },

  [RESEARCHER_HISTORY_MARK_AS_FAILED]: function(getState, payload, dispatch) {
    const {
      historyId,
      researcherId,
      workId
    } = payload;

    const promise = createAjaxRequest({
      url: `/history/failed/${historyId}`,
      method: 'POST'
    }).request;

    promise.done(() => {
      dispatch(fetchResearcherHistory({ researcherId, workId }));
    });
  }
});

//
// Reducers

export const reducers = createHandleActions({

  [CLEAR_RESEARCHER_HISTORY]: (state) => {
    return Object.assign({}, state, defaultState);
  }

}, defaultState, section);

