import _ from 'lodash';
import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import { createThunk, handleThunks } from 'Store/thunks';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import getNewResearcher from 'Utilities/Researcher/getNewResearcher';
import monitorNewItemsOptions from 'Utilities/Researcher/monitorNewItemsOptions';
import monitorOptions from 'Utilities/Researcher/monitorOptions';
import getSectionState from 'Utilities/State/getSectionState';
import updateSectionState from 'Utilities/State/updateSectionState';
import getNewWork from 'Utilities/Work/getNewWork';
import { set, update, updateItem } from './baseActions';
import createHandleActions from './Creators/createHandleActions';

//
// Variables

export const section = 'search';
let abortCurrentRequest = null;

//
// State

export const defaultState = {
  isFetching: false,
  isPopulated: false,
  error: null,
  isAdding: false,
  isAdded: false,
  addError: null,
  items: [],

  researcherDefaults: {
    rootFolderPath: '',
    monitor: monitorOptions[0].key,
    monitorNewItems: monitorNewItemsOptions[0].key,
    qualityProfileId: 0,
    metadataProfileId: 0,
    tags: []
  },

  workDefaults: {
    rootFolderPath: '',
    monitor: monitorOptions[0].key,
    monitorNewItems: monitorNewItemsOptions[0].key,
    qualityProfileId: 0,
    metadataProfileId: 0,
    tags: []
  }
};

export const persistState = [
  'search.workDefaults',
  'search.researcherDefaults'
];

//
// Actions Types

export const GET_SEARCH_RESULTS = 'search/getSearchResults';
export const ADD_RESEARCHER = 'search/addResearcher';
export const ADD_WORK = 'search/addWork';
export const CLEAR_SEARCH_RESULTS = 'search/clearSearchResults';
export const SET_RESEARCHER_ADD_DEFAULT = 'search/setResearcherAddDefault';
export const SET_WORK_ADD_DEFAULT = 'search/setWorkAddDefault';

//
// Action Creators

export const getSearchResults = createThunk(GET_SEARCH_RESULTS);
export const addResearcher = createThunk(ADD_RESEARCHER);
export const addWork = createThunk(ADD_WORK);
export const clearSearchResults = createAction(CLEAR_SEARCH_RESULTS);
export const setResearcherAddDefault = createAction(SET_RESEARCHER_ADD_DEFAULT);
export const setWorkAddDefault = createAction(SET_WORK_ADD_DEFAULT);

//
// Action Handlers

export const actionHandlers = handleThunks({

  [GET_SEARCH_RESULTS]: function(getState, payload, dispatch) {
    dispatch(set({ section, isFetching: true }));

    if (abortCurrentRequest) {
      abortCurrentRequest();
    }

    const { request, abortRequest } = createAjaxRequest({
      url: '/search',
      data: {
        term: payload.term
      }
    });

    abortCurrentRequest = abortRequest;

    request.done((data) => {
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

    request.fail((xhr) => {
      dispatch(set({
        section,
        isFetching: false,
        isPopulated: false,
        error: xhr.aborted ? null : xhr
      }));
    });
  },

  [ADD_RESEARCHER]: function(getState, payload, dispatch) {
    dispatch(set({ section, isAdding: true }));

    const foreignResearcherId = payload.foreignResearcherId;
    const items = getState().search.items;
    const itemToAdd = _.find(items, { foreignId: foreignResearcherId });
    const newResearcher = getNewResearcher(_.cloneDeep(itemToAdd.researcher), payload);

    const promise = createAjaxRequest({
      url: '/researcher',
      method: 'POST',
      dataType: 'json',
      contentType: 'application/json',
      data: JSON.stringify(newResearcher)
    }).request;

    promise.done((data) => {
      dispatch(batchActions([
        updateItem({ section: 'researchers', ...data }),

        set({
          section,
          isAdding: false,
          isAdded: true,
          addError: null
        })
      ]));
    });

    promise.fail((xhr) => {
      dispatch(set({
        section,
        isAdding: false,
        isAdded: false,
        addError: xhr
      }));
    });
  },

  [ADD_WORK]: function(getState, payload, dispatch) {
    dispatch(set({ section, isAdding: true }));

    const foreignWorkId = payload.foreignWorkId;
    const items = getState().search.items;
    const itemToAdd = _.find(items, { foreignId: foreignWorkId });
    const newWork = getNewWork(_.cloneDeep(itemToAdd.work), payload);

    const promise = createAjaxRequest({
      url: '/work',
      method: 'POST',
      dataType: 'json',
      contentType: 'application/json',
      data: JSON.stringify(newWork)
    }).request;

    promise.done((data) => {
      itemToAdd.work = data;
      dispatch(batchActions([
        updateItem({ section: 'researchers', ...data.researcher }),
        updateItem({ section: 'works', ...data }),
        updateItem({ section, ...itemToAdd }),

        set({
          section,
          isAdding: false,
          isAdded: true,
          addError: null
        })
      ]));
    });

    promise.fail((xhr) => {
      dispatch(set({
        section,
        isAdding: false,
        isAdded: false,
        addError: xhr
      }));
    });
  }
});

//
// Reducers

export const reducers = createHandleActions({

  [SET_RESEARCHER_ADD_DEFAULT]: function(state, { payload }) {
    const newState = getSectionState(state, section);

    newState.researcherDefaults = {
      ...newState.researcherDefaults,
      ...payload
    };

    return updateSectionState(state, section, newState);
  },

  [SET_WORK_ADD_DEFAULT]: function(state, { payload }) {
    const newState = getSectionState(state, section);

    newState.workDefaults = {
      ...newState.workDefaults,
      ...payload
    };

    return updateSectionState(state, section, newState);
  },

  [CLEAR_SEARCH_RESULTS]: function(state) {
    const {
      researcherDefaults,
      workDefaults,
      ...otherDefaultState
    } = defaultState;

    return Object.assign({}, state, otherDefaultState);
  }

}, defaultState, section);
