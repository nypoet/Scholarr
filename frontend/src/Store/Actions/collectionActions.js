import { createAction } from 'redux-actions';
import { sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import translate from 'Utilities/String/translate';
import createFetchHandler from './Creators/createFetchHandler';
import createHandleActions from './Creators/createHandleActions';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';
import createSetSettingValueReducer from './Creators/Reducers/createSetSettingValueReducer';
import createSetTableOptionReducer from './Creators/Reducers/createSetTableOptionReducer';

//
// Variables

export const section = 'collections';

//
// State

export const defaultState = {
  isFetching: false,
  isPopulated: false,
  error: null,
  isSaving: false,
  saveError: null,
  sortKey: 'position',
  sortDirection: sortDirections.ASCENDING,
  items: [],

  columns: [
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
      name: 'position',
      label: 'Number',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'releaseDate',
      label: 'Release Date',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'pageCount',
      label: 'Pages',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'rating',
      label: 'Rating',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'status',
      label: 'Status',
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

//
// Actions Types

export const FETCH_COLLECTIONS = 'collections/fetchCollections';
export const SET_COLLECTION_SORT = 'works/setCollectionSort';
export const SET_COLLECTION_TABLE_OPTION = 'works/setCollectionTableOption';
export const CLEAR_COLLECTIONS = 'collections/clearCollections';
export const SET_COLLECTION_VALUE = 'works/setWorkValue';

//
// Action Creators

export const fetchCollections = createThunk(FETCH_COLLECTIONS);
export const setCollectionSort = createAction(SET_COLLECTION_SORT);
export const setCollectionTableOption = createAction(SET_COLLECTION_TABLE_OPTION);
export const clearCollections = createAction(CLEAR_COLLECTIONS);

//
// Action Handlers

export const actionHandlers = handleThunks({
  [FETCH_COLLECTIONS]: createFetchHandler(section, '/collection')
});

//
// Reducers

export const reducers = createHandleActions({

  [SET_COLLECTION_SORT]: createSetClientSideCollectionSortReducer(section),

  [SET_COLLECTION_TABLE_OPTION]: createSetTableOptionReducer(section),

  [SET_COLLECTION_VALUE]: createSetSettingValueReducer(section),

  [CLEAR_COLLECTIONS]: (state) => {
    return Object.assign({}, state, {
      isFetching: false,
      isPopulated: false,
      error: null,
      items: []
    });
  }

}, defaultState, section);
