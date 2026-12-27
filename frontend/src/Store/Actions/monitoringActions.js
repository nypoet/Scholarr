import { createAction } from 'redux-actions';
import { filterBuilderTypes, filterBuilderValueTypes, sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import { set } from './baseActions';
import createHandleActions from './Creators/createHandleActions';
import createSetClientSideCollectionFilterReducer from './Creators/Reducers/createSetClientSideCollectionFilterReducer';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';
import { filterPredicates, filters } from './researcherActions';

//
// Variables

export const section = 'monitoring';

//
// State

export const defaultState = {
  isSaving: false,
  saveError: null,
  sortKey: 'sortName',
  sortDirection: sortDirections.ASCENDING,
  secondarySortKey: 'sortName',
  secondarySortDirection: sortDirections.ASCENDING,
  selectedFilterKey: 'all',
  filters,
  filterPredicates,

  filterBuilderProps: [
    {
      name: 'monitored',
      label: 'Monitored',
      type: filterBuilderTypes.EXACT,
      valueType: filterBuilderValueTypes.BOOL
    },
    {
      name: 'status',
      label: 'Status',
      type: filterBuilderTypes.EXACT,
      valueType: filterBuilderValueTypes.RESEARCHER_STATUS
    },
    {
      name: 'qualityProfileId',
      label: 'Quality Profile',
      type: filterBuilderTypes.EXACT,
      valueType: filterBuilderValueTypes.QUALITY_PROFILE
    },
    {
      name: 'metadataProfileId',
      label: 'Metadata Profile',
      type: filterBuilderTypes.EXACT,
      valueType: filterBuilderValueTypes.METADATA_PROFILE
    },
    {
      name: 'rootFolderPath',
      label: 'Root Folder Path',
      type: filterBuilderTypes.EXACT
    },
    {
      name: 'tags',
      label: 'Tags',
      type: filterBuilderTypes.ARRAY,
      valueType: filterBuilderValueTypes.TAG
    }
  ]
};

export const persistState = [
  'monitoring.sortKey',
  'monitoring.sortDirection',
  'monitoring.selectedFilterKey',
  'monitoring.customFilters'
];

//
// Actions Types

export const SET_MONITORING_SORT = 'monitoring/setMonitoringSort';
export const SET_MONITORING_FILTER = 'monitoring/setMonitoringFilter';
export const SAVE_MONITORING = 'monitoring/saveMonitoring';

//
// Action Creators

export const setMonitoringSort = createAction(SET_MONITORING_SORT);
export const setMonitoringFilter = createAction(SET_MONITORING_FILTER);
export const saveMonitoring = createThunk(SAVE_MONITORING);

//
// Action Handlers

export const actionHandlers = handleThunks({

  [SAVE_MONITORING]: function(getState, payload, dispatch) {
    const {
      researcherIds,
      monitored,
      monitor,
      monitorNewItems
    } = payload;

    const researchers = [];

    researcherIds.forEach((id) => {
      const researcherToUpdate = { id };

      if (payload.hasOwnProperty('monitored')) {
        researcherToUpdate.monitored = monitored;
      }

      researchers.push(researcherToUpdate);
    });

    dispatch(set({
      section,
      isSaving: true
    }));

    const promise = createAjaxRequest({
      url: '/monitoring',
      method: 'POST',
      data: JSON.stringify({
        researchers,
        monitoringOptions: { monitor },
        monitorNewItems
      }),
      dataType: 'json'
    }).request;

    promise.done((data) => {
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

  [SET_MONITORING_SORT]: createSetClientSideCollectionSortReducer(section),
  [SET_MONITORING_FILTER]: createSetClientSideCollectionFilterReducer(section)

}, defaultState, section);

