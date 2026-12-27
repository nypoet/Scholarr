import _ from 'lodash';
import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import { filterTypePredicates, filterTypes, sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import dateFilterPredicate from 'Utilities/Date/dateFilterPredicate';
import translate from 'Utilities/String/translate';
import { set, updateItem } from './baseActions';
import createFetchHandler from './Creators/createFetchHandler';
import createHandleActions from './Creators/createHandleActions';
import createRemoveItemHandler from './Creators/createRemoveItemHandler';
import createSaveProviderHandler from './Creators/createSaveProviderHandler';
import createSetSettingValueReducer from './Creators/Reducers/createSetSettingValueReducer';
import { fetchWorks } from './workActions';

//
// Variables

export const section = 'researchers';

export const filters = [
  {
    key: 'all',
    label: 'All',
    filters: []
  },
  {
    key: 'monitored',
    label: 'Monitored Only',
    filters: [
      {
        key: 'monitored',
        value: true,
        type: filterTypes.EQUAL
      }
    ]
  },
  {
    key: 'unmonitored',
    label: 'Unmonitored Only',
    filters: [
      {
        key: 'monitored',
        value: false,
        type: filterTypes.EQUAL
      }
    ]
  },
  {
    key: 'continuing',
    label: 'Continuing Only',
    filters: [
      {
        key: 'status',
        value: 'continuing',
        type: filterTypes.EQUAL
      }
    ]
  },
  {
    key: 'ended',
    label: 'Ended Only',
    filters: [
      {
        key: 'status',
        value: 'ended',
        type: filterTypes.EQUAL
      }
    ]
  },
  {
    key: 'missing',
    label: () => translate('MissingBooks'),
    filters: [
      {
        key: 'missing',
        value: true,
        type: filterTypes.EQUAL
      }
    ]
  }
];

export const filterPredicates = {
  missing: function(item) {
    const { statistics = {} } = item;

    return statistics.workCount - statistics.workFileCount > 0;
  },

  nextWork: function(item, filterValue, type) {
    return dateFilterPredicate(item.nextWork, filterValue, type);
  },

  lastWork: function(item, filterValue, type) {
    return dateFilterPredicate(item.lastWork, filterValue, type);
  },

  added: function(item, filterValue, type) {
    return dateFilterPredicate(item.added, filterValue, type);
  },

  // No longer offered in the filter builder (papers have no ratings, #56); kept so filters saved
  // before still work
  ratings: function(item, filterValue, type) {
    const predicate = filterTypePredicates[type];

    return predicate(item.ratings.value * 10, filterValue);
  },

  workCount: function(item, filterValue, type) {
    const predicate = filterTypePredicates[type];
    const workCount = item.statistics ? item.statistics.workCount : 0;

    return predicate(workCount, filterValue);
  },

  sizeOnDisk: function(item, filterValue, type) {
    const predicate = filterTypePredicates[type];
    const sizeOnDisk = item.statistics && item.statistics.sizeOnDisk ?
      item.statistics.sizeOnDisk :
      0;

    return predicate(sizeOnDisk, filterValue);
  }
};

export const sortPredicates = {
  status: function(item) {
    let result = 0;

    if (item.monitored) {
      result += 2;
    }

    if (item.status === 'continuing') {
      result++;
    }

    return result;
  },

  sizeOnDisk: function(item) {
    const { statistics = {} } = item;

    return statistics.sizeOnDisk || 0;
  }
};

//
// State

export const defaultState = {
  isFetching: false,
  isPopulated: false,
  error: null,
  isSaving: false,
  saveError: null,
  items: [],
  sortKey: 'sortName',
  sortDirection: sortDirections.ASCENDING,
  pendingChanges: {}
};

//
// Actions Types

export const FETCH_RESEARCHER = 'researchers/fetchResearcher';
export const SET_RESEARCHER_VALUE = 'researchers/setResearcherValue';
export const SAVE_RESEARCHER = 'researchers/saveResearcher';
export const DELETE_RESEARCHER = 'researchers/deleteResearcher';

export const TOGGLE_RESEARCHER_MONITORED = 'researchers/toggleResearcherMonitored';
export const TOGGLE_WORK_MONITORED = 'researchers/toggleWorkMonitored';
export const UPDATE_WORK_MONITORED = 'researchers/updateWorkMonitored';

//
// Action Creators

export const fetchResearcher = createThunk(FETCH_RESEARCHER);
export const saveResearcher = createThunk(SAVE_RESEARCHER, (payload) => {
  const newPayload = {
    ...payload
  };

  if (payload.moveFiles) {
    newPayload.queryParams = {
      moveFiles: true
    };
  }

  delete newPayload.moveFiles;

  return newPayload;
});

export const deleteResearcher = createThunk(DELETE_RESEARCHER, (payload) => {
  return {
    ...payload,
    queryParams: {
      deleteFiles: payload.deleteFiles,
      addImportListExclusion: payload.addImportListExclusion
    }
  };
});

export const toggleResearcherMonitored = createThunk(TOGGLE_RESEARCHER_MONITORED);
export const toggleWorkMonitored = createThunk(TOGGLE_WORK_MONITORED);
export const updateWorkMonitor = createThunk(UPDATE_WORK_MONITORED);

export const setResearcherValue = createAction(SET_RESEARCHER_VALUE, (payload) => {
  return {
    section,
    ...payload
  };
});

//
// Helpers

function getSaveAjaxOptions({ ajaxOptions, payload }) {
  if (payload.moveFolder) {
    ajaxOptions.url = `${ajaxOptions.url}?moveFolder=true`;
  }

  return ajaxOptions;
}

//
// Action Handlers

export const actionHandlers = handleThunks({

  [FETCH_RESEARCHER]: createFetchHandler(section, '/researcher'),
  [SAVE_RESEARCHER]: createSaveProviderHandler(section, '/researcher', { getAjaxOptions: getSaveAjaxOptions }),
  [DELETE_RESEARCHER]: createRemoveItemHandler(section, '/researcher'),

  [TOGGLE_RESEARCHER_MONITORED]: (getState, payload, dispatch) => {
    const {
      researcherId: id,
      monitored
    } = payload;

    const researcher = _.find(getState().researchers.items, { id });

    dispatch(updateItem({
      id,
      section,
      isSaving: true
    }));

    const promise = createAjaxRequest({
      url: `/researcher/${id}`,
      method: 'PUT',
      data: JSON.stringify({
        ...researcher,
        monitored
      }),
      dataType: 'json'
    }).request;

    promise.done((data) => {
      dispatch(updateItem({
        id,
        section,
        isSaving: false,
        monitored
      }));
    });

    promise.fail((xhr) => {
      dispatch(updateItem({
        id,
        section,
        isSaving: false
      }));
    });
  },

  [TOGGLE_WORK_MONITORED]: function(getState, payload, dispatch) {
    const {
      researcherId: id,
      seasonNumber,
      monitored
    } = payload;

    const researcher = _.find(getState().researchers.items, { id });
    const seasons = _.cloneDeep(researcher.seasons);
    const season = _.find(seasons, { seasonNumber });

    season.isSaving = true;

    dispatch(updateItem({
      id,
      section,
      seasons
    }));

    season.monitored = monitored;

    const promise = createAjaxRequest({
      url: `/researcher/${id}`,
      method: 'PUT',
      data: JSON.stringify({
        ...researcher,
        seasons
      }),
      dataType: 'json'
    }).request;

    promise.done((data) => {
      const works = _.filter(getState().works.items, { researcherId: id, seasonNumber });

      dispatch(batchActions([
        updateItem({
          id,
          section,
          ...data
        }),

        ...works.map((work) => {
          return updateItem({
            id: work.id,
            section: 'works',
            monitored
          });
        })
      ]));
    });

    promise.fail((xhr) => {
      dispatch(updateItem({
        id,
        section,
        seasons: researcher.seasons
      }));
    });
  },

  [UPDATE_WORK_MONITORED]: function(getState, payload, dispatch) {
    const {
      id,
      monitor
    } = payload;

    const researcherToUpdate = { id };

    if (monitor !== 'None') {
      researcherToUpdate.monitored = true;
    }

    dispatch(set({
      section,
      isSaving: true
    }));

    const promise = createAjaxRequest({
      url: '/monitoring',
      method: 'POST',
      data: JSON.stringify({
        researchers: [{ id }],
        monitoringOptions: { monitor }
      }),
      dataType: 'json'
    }).request;

    promise.done((data) => {
      dispatch(fetchWorks({ researcherId: id }));

      dispatch(set({
        section,
        isSaving: false,
        saveError: null
      }));
    });

    promise.fail((xhr) => {
      dispatch(set({
        section,
        isSaving: false,
        saveError: xhr
      }));
    });
  }
});

//
// Reducers

export const reducers = createHandleActions({

  [SET_RESEARCHER_VALUE]: createSetSettingValueReducer(section)

}, defaultState, section);
