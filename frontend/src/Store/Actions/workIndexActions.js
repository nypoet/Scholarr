import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import { filterBuilderTypes, filterBuilderValueTypes, filterTypePredicates, sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import sortByName from 'Utilities/Array/sortByName';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import translate from 'Utilities/String/translate';
import paperFieldColumns from 'Work/paperFieldColumns';
import { set, updateItem } from './baseActions';
import createHandleActions from './Creators/createHandleActions';
import createSetClientSideCollectionFilterReducer from './Creators/Reducers/createSetClientSideCollectionFilterReducer';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';
import createSetTableOptionReducer from './Creators/Reducers/createSetTableOptionReducer';
import { filterPredicates, filters, sortPredicates } from './workActions';

//
// Variables

export const section = 'workIndex';

//
// State

export const defaultState = {
  isSaving: false,
  saveError: null,
  isDeleting: false,
  deleteError: null,
  sortKey: 'title',
  sortDirection: sortDirections.ASCENDING,
  secondarySortKey: 'title',
  secondarySortDirection: sortDirections.ASCENDING,
  view: 'posters',

  posterOptions: {
    // Raised when saved choices need a change, see migratePosterLines
    linesVersion: 2,
    detailedProgressBar: false,
    size: 'large',
    showTitle: true,
    showResearcher: true,
    showMonitored: true,
    showQualityProfile: false,
    showVenue: true,
    showCitations: false,
    showVersion: false,
    showDoi: false,
    showSearchAction: false
  },

  overviewOptions: {
    detailedProgressBar: false,
    size: 'medium',
    showReleaseDate: true,
    showMonitored: true,
    showQualityProfile: true,
    showVenue: true,
    showCitations: true,
    showVersion: false,
    showDoi: false,
    showAdded: false,
    showPath: false,
    showSizeOnDisk: false,
    showSearchAction: false
  },

  tableOptions: {
    showSearchAction: false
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
      name: 'status',
      columnLabel: 'Status',
      isSortable: true,
      isVisible: true,
      isModifiable: false
    },
    {
      name: 'title',
      label: () => translate('Book'),
      isSortable: true,
      isVisible: true,
      isModifiable: false
    },
    {
      name: 'researcherName',
      label: () => translate('Author'),
      isSortable: true,
      isVisible: true,
      isModifiable: true
    },
    {
      name: 'releaseDate',
      label: 'Release Date',
      isSortable: true,
      isVisible: false
    },
    ...paperFieldColumns(),
    {
      name: 'qualityProfileId',
      label: 'Quality Profile',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'added',
      label: 'Added',
      isSortable: true,
      isVisible: false
    },
    {
      name: 'workFileCount',
      label: 'File Count',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'path',
      label: 'Path',
      isSortable: true,
      isVisible: false
    },
    {
      name: 'sizeOnDisk',
      label: 'Size on Disk',
      isSortable: true,
      isVisible: false
    },
    {
      name: 'genres',
      label: () => translate('Topics'),
      isSortable: false,
      isVisible: false
    },
    {
      name: 'tags',
      label: 'Tags',
      isSortable: false,
      isVisible: false
    },
    {
      name: 'actions',
      columnLabel: 'Actions',
      isVisible: true,
      isModifiable: false
    }
  ],

  sortPredicates: {
    ...sortPredicates,

    researcherName: function(item) {
      return item.researcher.sortName;
    },

    workFileCount: function(item) {
      const { statistics = {} } = item;

      return statistics.workFileCount || 0;
    }
  },

  selectedFilterKey: 'all',

  filters,

  filterPredicates: {
    ...filterPredicates,

    researcher: function(item, filterValue, type) {
      const predicate = filterTypePredicates[type];

      return predicate(item.researcher.researcherName, filterValue);
    },

    anyVersionOk: function(item, filterValue, type) {
      const predicate = filterTypePredicates[type];

      return predicate(item.anyVersionOk, filterValue);
    }
  },

  filterBuilderProps: [
    {
      name: 'researcher',
      label: () => translate('Author'),
      type: filterBuilderTypes.STRING
    },
    {
      name: 'title',
      label: 'Title',
      type: filterBuilderTypes.STRING
    },
    {
      name: 'monitored',
      label: 'Monitored',
      type: filterBuilderTypes.EXACT,
      valueType: filterBuilderValueTypes.BOOL
    },
    {
      name: 'anyVersionOk',
      label: 'Automatic Release Switching',
      type: filterBuilderTypes.EXACT,
      valueType: filterBuilderValueTypes.BOOL
    },
    {
      name: 'qualityProfileId',
      label: 'Quality Profile',
      type: filterBuilderTypes.EXACT,
      valueType: filterBuilderValueTypes.QUALITY_PROFILE
    },
    {
      name: 'releaseDate',
      label: 'Release Date',
      type: filterBuilderTypes.DATE,
      valueType: filterBuilderValueTypes.DATE
    },
    {
      name: 'added',
      label: 'Added',
      type: filterBuilderTypes.DATE,
      valueType: filterBuilderValueTypes.DATE
    },
    {
      name: 'workFileCount',
      label: 'File Count',
      type: filterBuilderTypes.NUMBER
    },
    {
      name: 'path',
      label: 'Path',
      type: filterBuilderTypes.STRING
    },
    {
      name: 'sizeOnDisk',
      label: 'Size on Disk',
      type: filterBuilderTypes.NUMBER,
      valueType: filterBuilderValueTypes.BYTES
    },
    {
      name: 'genres',
      label: () => translate('Topics'),
      type: filterBuilderTypes.ARRAY,
      optionsSelector: function(items) {
        const tagList = items.reduce((acc, Work) => {
          Work.genres.forEach((genre) => {
            acc.push({
              id: genre,
              name: genre
            });
          });

          return acc;
        }, []);

        return tagList.sort(sortByName);
      }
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
  'workIndex.sortKey',
  'workIndex.sortDirection',
  'workIndex.selectedFilterKey',
  'workIndex.customFilters',
  'workIndex.view',
  'workIndex.columns',
  'workIndex.posterOptions',
  'workIndex.bannerOptions',
  'workIndex.overviewOptions',
  'workIndex.tableOptions'
];

//
// Actions Types

export const SET_WORK_SORT = 'workIndex/setWorkSort';
export const SET_WORK_FILTER = 'workIndex/setWorkFilter';
export const SET_WORK_VIEW = 'workIndex/setWorkView';
export const SET_WORK_TABLE_OPTION = 'workIndex/setWorkTableOption';
export const SET_WORK_POSTER_OPTION = 'workIndex/setWorkPosterOption';
export const SET_WORK_BANNER_OPTION = 'workIndex/setWorkBannerOption';
export const SET_WORK_OVERVIEW_OPTION = 'workIndex/setWorkOverviewOption';
export const SAVE_WORK_EDITOR = 'workEditor/saveWorkEditor';
export const BULK_DELETE_WORK = 'workEditor/bulkDeleteWork';

//
// Action Creators

export const setWorkSort = createAction(SET_WORK_SORT);
export const setWorkFilter = createAction(SET_WORK_FILTER);
export const setWorkView = createAction(SET_WORK_VIEW);
export const setWorkTableOption = createAction(SET_WORK_TABLE_OPTION);
export const setWorkPosterOption = createAction(SET_WORK_POSTER_OPTION);
export const setWorkBannerOption = createAction(SET_WORK_BANNER_OPTION);
export const setWorkOverviewOption = createAction(SET_WORK_OVERVIEW_OPTION);
export const saveWorkEditor = createThunk(SAVE_WORK_EDITOR);
export const bulkDeleteWork = createThunk(BULK_DELETE_WORK);

//
// Action Handlers

export const actionHandlers = handleThunks({
  [SAVE_WORK_EDITOR]: function(getState, payload, dispatch) {
    dispatch(set({
      section,
      isSaving: true
    }));

    const promise = createAjaxRequest({
      url: '/work/editor',
      method: 'PUT',
      data: JSON.stringify(payload),
      dataType: 'json'
    }).request;

    promise.done((data) => {
      dispatch(batchActions([
        ...data.map((work) => {
          return updateItem({
            id: work.id,
            section: 'works',
            ...work
          });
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
  },

  [BULK_DELETE_WORK]: function(getState, payload, dispatch) {
    dispatch(set({
      section,
      isDeleting: true
    }));

    const promise = createAjaxRequest({
      url: '/work/editor',
      method: 'DELETE',
      data: JSON.stringify(payload),
      dataType: 'json'
    }).request;

    promise.done(() => {
      // SignalR will take care of removing the work from the collection

      dispatch(set({
        section,
        isDeleting: false,
        deleteError: null
      }));
    });

    promise.fail((xhr) => {
      dispatch(set({
        section,
        isDeleting: false,
        deleteError: xhr
      }));
    });
  }
});

//
// Reducers

export const reducers = createHandleActions({

  [SET_WORK_SORT]: createSetClientSideCollectionSortReducer(section),
  [SET_WORK_FILTER]: createSetClientSideCollectionFilterReducer(section),

  [SET_WORK_VIEW]: function(state, { payload }) {
    return Object.assign({}, state, { view: payload.view });
  },

  [SET_WORK_TABLE_OPTION]: createSetTableOptionReducer(section),

  [SET_WORK_POSTER_OPTION]: function(state, { payload }) {
    const posterOptions = state.posterOptions;

    return {
      ...state,
      posterOptions: {
        ...posterOptions,
        ...payload
      }
    };
  },

  [SET_WORK_BANNER_OPTION]: function(state, { payload }) {
    const bannerOptions = state.bannerOptions;

    return {
      ...state,
      bannerOptions: {
        ...bannerOptions,
        ...payload
      }
    };
  },

  [SET_WORK_OVERVIEW_OPTION]: function(state, { payload }) {
    const overviewOptions = state.overviewOptions;

    return {
      ...state,
      overviewOptions: {
        ...overviewOptions,
        ...payload
      }
    };
  }

}, defaultState, section);
