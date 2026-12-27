import _ from 'lodash';
import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import { sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import workEntities from 'Work/workEntities';
import { removeItem, set, updateItem } from './baseActions';
import createFetchHandler from './Creators/createFetchHandler';
import createHandleActions from './Creators/createHandleActions';
import createRemoveItemHandler from './Creators/createRemoveItemHandler';
import createClearReducer from './Creators/Reducers/createClearReducer';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';
import createSetTableOptionReducer from './Creators/Reducers/createSetTableOptionReducer';

//
// Variables

export const section = 'workFiles';

//
// State

export const defaultState = {
  isFetching: false,
  isPopulated: false,
  sortKey: 'path',
  sortDirection: sortDirections.ASCENDING,

  error: null,
  isDeleting: false,
  deleteError: null,
  isSaving: false,
  saveError: null,
  items: [],

  sortPredicates: {
    quality: function(item, direction) {
      return item.quality ? item.qualityWeight : 0;
    }
  },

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
      name: 'path',
      label: 'Path',
      isSortable: true,
      isVisible: true,
      isModifiable: false
    },
    {
      name: 'size',
      label: 'Size',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'dateAdded',
      label: 'Date Added',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'quality',
      label: 'Quality',
      isSortable: true,
      isVisible: true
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
  'workFiles.sortKey',
  'workFiles.sortDirection'
];

//
// Actions Types

export const FETCH_WORK_FILES = 'workFiles/fetchWorkFiles';
export const DELETE_WORK_FILE = 'workFiles/deleteWorkFile';
export const DELETE_WORK_FILES = 'workFiles/deleteWorkFiles';
export const UPDATE_WORK_FILES = 'workFiles/updateWorkFiles';
export const SET_WORK_FILES_SORT = 'workFiles/setWorkFilesSort';
export const SET_WORK_FILES_TABLE_OPTION = 'workFiles/setWorkFilesTableOption';
export const CLEAR_WORK_FILES = 'workFiles/clearWorkFiles';

//
// Action Creators

export const fetchWorkFiles = createThunk(FETCH_WORK_FILES);
export const deleteWorkFile = createThunk(DELETE_WORK_FILE);
export const deleteWorkFiles = createThunk(DELETE_WORK_FILES);
export const updateWorkFiles = createThunk(UPDATE_WORK_FILES);
export const setWorkFilesSort = createAction(SET_WORK_FILES_SORT);
export const setWorkFilesTableOption = createAction(SET_WORK_FILES_TABLE_OPTION);
export const clearWorkFiles = createAction(CLEAR_WORK_FILES);

//
// Helpers

const deleteWorkFileHelper = createRemoveItemHandler(section, '/workFile');

//
// Action Handlers

export const actionHandlers = handleThunks({
  [FETCH_WORK_FILES]: createFetchHandler(section, '/workFile'),

  [DELETE_WORK_FILE]: function(getState, payload, dispatch) {
    const {
      id: workFileId,
      workEntity: workEntity = workEntities.WORKS
    } = payload;

    const workSection = _.last(workEntity.split('.'));
    const deletePromise = deleteWorkFileHelper(getState, payload, dispatch);

    deletePromise.done(() => {
      const works = getState().works.items;
      const worksWithRemovedFiles = _.filter(works, { workFileId });

      dispatch(batchActions([
        ...worksWithRemovedFiles.map((work) => {
          return updateItem({
            section: workSection,
            ...work,
            workFileId: 0,
            hasFile: false
          });
        })
      ]));
    });
  },

  [DELETE_WORK_FILES]: function(getState, payload, dispatch) {
    const {
      workFileIds: workFileIds
    } = payload;

    dispatch(set({ section, isDeleting: true }));

    const promise = createAjaxRequest({
      url: '/workFile/bulk',
      method: 'DELETE',
      dataType: 'json',
      data: JSON.stringify({ workFileIds })
    }).request;

    promise.done(() => {
      const works = getState().works.items;
      const worksWithRemovedFiles = workFileIds.reduce((acc, workFileId) => {
        acc.push(..._.filter(works, { workFileId }));

        return acc;
      }, []);

      dispatch(batchActions([
        ...workFileIds.map((id) => {
          return removeItem({ section, id });
        }),

        ...worksWithRemovedFiles.map((work) => {
          return updateItem({
            section: 'works',
            ...work,
            workFileId: 0,
            hasFile: false
          });
        }),

        set({
          section,
          isDeleting: false,
          deleteError: null
        })
      ]));
    });

    promise.fail((xhr) => {
      dispatch(set({
        section,
        isDeleting: false,
        deleteError: xhr
      }));
    });
  },

  [UPDATE_WORK_FILES]: function(getState, payload, dispatch) {
    const {
      workFileIds,
      quality
    } = payload;

    dispatch(set({ section, isSaving: true }));

    const requestData = {
      workFileIds
    };

    if (quality) {
      requestData.quality = quality;
    }

    const promise = createAjaxRequest({
      url: '/workFile/editor',
      method: 'PUT',
      dataType: 'json',
      data: JSON.stringify(requestData)
    }).request;

    promise.done((data) => {
      dispatch(batchActions([
        ...workFileIds.map((id) => {
          const props = {};

          const workFile = data.find((file) => file.id === id);

          props.qualityCutoffNotMet = workFile.qualityCutoffNotMet;

          if (quality) {
            props.quality = quality;
          }

          return updateItem({ section, id, ...props });
        }),

        set({
          section,
          isSaving: false,
          saveError: null
        })
      ]));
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
  [SET_WORK_FILES_SORT]: createSetClientSideCollectionSortReducer(section),
  [SET_WORK_FILES_TABLE_OPTION]: createSetTableOptionReducer(section),

  [CLEAR_WORK_FILES]: createClearReducer(section, {
    isFetching: false,
    isPopulated: false,
    error: null,
    items: []
  })

}, defaultState, section);
