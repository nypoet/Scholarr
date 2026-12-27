import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import { createThunk, handleThunks } from 'Store/thunks';
import getProviderState from 'Utilities/State/getProviderState';
import { updateItem } from './baseActions';
import createFetchHandler from './Creators/createFetchHandler';
import createHandleActions from './Creators/createHandleActions';
import createClearReducer from './Creators/Reducers/createClearReducer';

//
// Variables

export const section = 'versions';

//
// State

export const defaultState = {
  isFetching: false,
  isPopulated: false,
  error: null,
  items: [],
  itemMap: {}
};

//
// Actions Types

export const FETCH_VERSIONS = 'versions/fetchVersions';
export const CLEAR_VERSIONS = 'versions/clearVersions';
export const SAVE_VERSIONS = 'versions/saveVersions';

//
// Action Creators

export const fetchVersions = createThunk(FETCH_VERSIONS);
export const clearVersions = createAction(CLEAR_VERSIONS);
export const saveVersions = createThunk(SAVE_VERSIONS);

//
// Action Handlers

export const actionHandlers = handleThunks({
  [FETCH_VERSIONS]: createFetchHandler(section, '/version'),

  [SAVE_VERSIONS]: function(getState, payload, dispatch) {
    const {
      id,
      ...otherPayload
    } = payload;

    const saveData = getProviderState({ id, ...otherPayload }, getState, 'works');

    // Only there when a version was changed
    dispatch(batchActions([
      ...(saveData.versions || []).map((version) => {
        return updateItem({
          id: version.id,
          section: 'versions',
          ...version
        });
      })
    ]));
  }
});

//
// Reducers
export const reducers = createHandleActions({

  [CLEAR_VERSIONS]: createClearReducer(section, {
    isFetching: false,
    isPopulated: false,
    error: null,
    items: [],
    itemMap: {}
  })

}, defaultState, section);
