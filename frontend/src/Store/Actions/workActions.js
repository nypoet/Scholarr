import _ from 'lodash';
import moment from 'moment';
import React from 'react';
import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import Icon from 'Components/Icon';
import { filterTypePredicates, filterTypes, icons, sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import dateFilterPredicate from 'Utilities/Date/dateFilterPredicate';
import translate from 'Utilities/String/translate';
import paperFieldColumns from 'Work/paperFieldColumns';
import workEntities from 'Work/workEntities';
import { removeItem, set, update, updateItem } from './baseActions';
import createHandleActions from './Creators/createHandleActions';
import createRemoveItemHandler from './Creators/createRemoveItemHandler';
import createSaveProviderHandler from './Creators/createSaveProviderHandler';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';
import createSetSettingValueReducer from './Creators/Reducers/createSetSettingValueReducer';
import createSetTableOptionReducer from './Creators/Reducers/createSetTableOptionReducer';

//
// Variables

export const section = 'works';

export const filters = [
  {
    key: 'all',
    label: () => translate('All'),
    filters: []
  },
  {
    key: 'monitored',
    label: () => translate('Monitored'),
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
    label: () => translate('Unmonitored'),
    filters: [
      {
        key: 'monitored',
        value: false,
        type: filterTypes.EQUAL
      }
    ]
  },
  {
    key: 'missing',
    label: () => translate('Missing'),
    filters: [
      {
        key: 'monitored',
        value: true,
        type: filterTypes.EQUAL
      },
      {
        key: 'missing',
        value: true,
        type: filterTypes.EQUAL
      }
    ]
  },
  {
    key: 'wanted',
    label: () => translate('Wanted'),
    filters: [
      {
        key: 'monitored',
        value: true,
        type: filterTypes.EQUAL
      },
      {
        key: 'missing',
        value: true,
        type: filterTypes.EQUAL
      },
      {
        key: 'releaseDate',
        value: moment(),
        type: filterTypes.LESS_THAN
      }
    ]
  },
  {
    key: 'merged',
    label: () => translate('Merged'),
    filters: [
      {
        key: 'merged',
        value: true,
        type: filterTypes.EQUAL
      }
    ]
  }
];

export const filterPredicates = {
  // Works with a preprint merged into them (#101)
  merged: function(item) {
    return !!item.mergedPreprints?.length;
  },

  missing: function(item) {
    const { statistics = {} } = item;

    return !statistics.hasOwnProperty('workFileCount') || statistics.workFileCount === 0;
  },

  releaseDate: function(item, filterValue, type) {
    return dateFilterPredicate(item.releaseDate, filterValue, type);
  },

  added: function(item, filterValue, type) {
    return dateFilterPredicate(item.added, filterValue, type);
  },

  qualityProfileId: function(item, filterValue, type) {
    const predicate = filterTypePredicates[type];

    return predicate(item.researcher.qualityProfileId, filterValue);
  },

  path: function(item, filterValue, type) {
    const predicate = filterTypePredicates[type];

    return predicate(item.researcher.path, filterValue);
  },

  workFileCount: function(item, filterValue, type) {
    const predicate = filterTypePredicates[type];
    const workCount = item.statistics ? item.statistics.workFileCount : 0;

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
  sizeOnDisk: function(item) {
    const { statistics = {} } = item;

    return statistics.sizeOnDisk || 0;
  },

  path: function(item) {
    return item.researcher.path;
  },

  collection: function(item) {
    return item.collectionTitle;
  },

  status: function(item) {
    let result = 0;

    const hasWorkFile = !!item.statistics?.workFileCount;
    const isAvailable = Date.parse(item.releaseDate) < new Date();

    if (isAvailable) {
      result++;
    }

    if (item.monitored) {
      result += 2;
    }

    if (hasWorkFile) {
      result += 4;
    }

    return result;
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
  sortKey: 'releaseDate',
  sortDirection: sortDirections.DESCENDING,
  items: [],
  pendingChanges: {},
  sortPredicates: {},

  columns: [
    {
      name: 'select',
      columnLabel: 'Select',
      isSortable: false,
      isVisible: true,
      isModifiable: false,
      isHidden: true
    },
    {
      name: 'monitored',
      columnLabel: 'Monitored',
      isVisible: true,
      isModifiable: false
    },
    {
      name: 'title',
      label: 'Title',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'collection',
      label: () => translate('Series'),
      isSortable: true,
      isVisible: false
    },
    {
      name: 'releaseDate',
      label: 'Release Date',
      isSortable: true,
      isVisible: true
    },
    ...paperFieldColumns(),
    {
      name: 'pageCount',
      label: () => translate('Pages'),
      isSortable: true,
      isVisible: false
    },
    {
      name: 'indexerFlags',
      columnLabel: () => translate('IndexerFlags'),
      label: React.createElement(Icon, {
        name: icons.FLAG,
        title: () => translate('IndexerFlags')
      }),
      isVisible: false
    },
    {
      name: 'status',
      label: 'Status',
      isVisible: true,
      isSortable: true
    },
    {
      name: 'actions',
      columnLabel: 'Actions',
      isVisible: true,
      isModifiable: false
    }
  ]
};

export const persistState = [
  'works.sortKey',
  'works.sortDirection',
  'works.columns'
];

//
// Actions Types

export const FETCH_WORKS = 'works/fetchWorks';
export const SET_WORKS_SORT = 'works/setWorksSort';
export const SET_WORKS_TABLE_OPTION = 'works/setWorksTableOption';
export const CLEAR_WORKS = 'works/clearWorks';
export const SET_WORK_VALUE = 'works/setWorkValue';
export const SAVE_WORK = 'works/saveWork';
export const DELETE_WORK = 'works/deleteWork';
export const DELETE_RESEARCHER_WORKS = 'works/deleteResearcherWorks';
export const TOGGLE_WORK_MONITORED = 'works/toggleWorkMonitored';
export const TOGGLE_WORKS_MONITORED = 'works/toggleWorksMonitored';

//
// Action Creators

export const fetchWorks = createThunk(FETCH_WORKS);
export const setWorksSort = createAction(SET_WORKS_SORT);
export const setWorksTableOption = createAction(SET_WORKS_TABLE_OPTION);
export const clearWorks = createAction(CLEAR_WORKS);
export const toggleWorkMonitored = createThunk(TOGGLE_WORK_MONITORED);
export const toggleWorksMonitored = createThunk(TOGGLE_WORKS_MONITORED);

export const saveWork = createThunk(SAVE_WORK);

export const deleteWork = createThunk(DELETE_WORK, (payload) => {
  return {
    ...payload,
    queryParams: {
      deleteFiles: payload.deleteFiles,
      addImportListExclusion: payload.addImportListExclusion
    }
  };
});

export const deleteResearcherWorks = createThunk(DELETE_RESEARCHER_WORKS, (payload) => {
  return {
    ...payload,
    queryParams: {
      researcherId: payload.researcherId
    }
  };
});

export const setWorkValue = createAction(SET_WORK_VALUE, (payload) => {
  return {
    section: 'works',
    ...payload
  };
});

//
// Action Handlers

export const actionHandlers = handleThunks({
  [FETCH_WORKS]: function(getState, payload, dispatch) {
    dispatch(set({ section, isFetching: true }));

    const { request, abortRequest } = createAjaxRequest({
      url: '/work',
      data: payload,
      traditional: true
    });

    request.done((data) => {
      // Preserve works for other researchers we didn't fetch
      if (payload.hasOwnProperty('researcherId')) {
        const oldWorks = getState().works.items;
        const fetchedIds = new Set(data.map((x) => x.id));
        const newWorks = oldWorks.filter((x) => x.researcherId !== payload.researcherId && !fetchedIds.has(x.id));
        data = newWorks.concat(data);
      }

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

    return abortRequest;
  },

  [SAVE_WORK]: createSaveProviderHandler(section, '/work'),
  [DELETE_WORK]: createRemoveItemHandler(section, '/work'),

  [DELETE_RESEARCHER_WORKS]: function(getState, payload, dispatch) {
    const { researcherId } = payload;
    const works = getState().works.items;

    const toDelete = works.filter((x) => x.researcherId === researcherId);

    dispatch(batchActions(toDelete.map((b) => removeItem({ section, id: b.id }))));
  },

  [TOGGLE_WORK_MONITORED]: function(getState, payload, dispatch) {
    const {
      workId,
      workEntity = workEntities.WORKS,
      monitored
    } = payload;

    const workSection = _.last(workEntity.split('.'));

    dispatch(updateItem({
      id: workId,
      section: workSection,
      isSaving: true
    }));

    const promise = createAjaxRequest({
      url: `/work/${workId}`,
      method: 'PUT',
      data: JSON.stringify({ monitored }),
      dataType: 'json'
    }).request;

    promise.done((data) => {
      dispatch(updateItem({
        id: workId,
        section: workSection,
        isSaving: false,
        monitored
      }));
    });

    promise.fail((xhr) => {
      dispatch(updateItem({
        id: workId,
        section: workSection,
        isSaving: false
      }));
    });
  },

  [TOGGLE_WORKS_MONITORED]: function(getState, payload, dispatch) {
    const {
      workIds,
      workEntity = workEntities.WORKS,
      monitored
    } = payload;

    dispatch(batchActions(
      workIds.map((workId) => {
        return updateItem({
          id: workId,
          section: workEntity,
          isSaving: true
        });
      })
    ));

    const promise = createAjaxRequest({
      url: '/work/monitor',
      method: 'PUT',
      data: JSON.stringify({ workIds, monitored }),
      dataType: 'json'
    }).request;

    promise.done((data) => {
      dispatch(batchActions(
        workIds.map((workId) => {
          return updateItem({
            id: workId,
            section: workEntity,
            isSaving: false,
            monitored
          });
        })
      ));
    });

    promise.fail((xhr) => {
      dispatch(batchActions(
        workIds.map((workId) => {
          return updateItem({
            id: workId,
            section: workEntity,
            isSaving: false
          });
        })
      ));
    });
  }
});

//
// Reducers

export const reducers = createHandleActions({

  [SET_WORKS_SORT]: createSetClientSideCollectionSortReducer(section),

  [SET_WORKS_TABLE_OPTION]: createSetTableOptionReducer(section),

  [SET_WORK_VALUE]: createSetSettingValueReducer(section),

  [CLEAR_WORKS]: (state) => {
    return Object.assign({}, state, {
      isFetching: false,
      isPopulated: false,
      error: null,
      items: []
    });
  }

}, defaultState, section);
