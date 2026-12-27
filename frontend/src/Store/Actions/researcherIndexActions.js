import { createAction } from 'redux-actions';
import { batchActions } from 'redux-batched-actions';
import { filterBuilderTypes, filterBuilderValueTypes, filterTypePredicates, sortDirections } from 'Helpers/Props';
import {
  researcherStatColumns,
  researcherStatFilterBuilderProps,
  researcherStatFilterPredicates,
  researcherStatSortPredicates
} from 'Researcher/researcherStatColumns';
import { createThunk, handleThunks } from 'Store/thunks';
import sortByName from 'Utilities/Array/sortByName';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import translate from 'Utilities/String/translate';
import { set, updateItem } from './baseActions';
import createHandleActions from './Creators/createHandleActions';
import createSetClientSideCollectionFilterReducer from './Creators/Reducers/createSetClientSideCollectionFilterReducer';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';
import createSetTableOptionReducer from './Creators/Reducers/createSetTableOptionReducer';
import { filterPredicates, filters, sortPredicates } from './researcherActions';

//
// Variables

export const section = 'researcherIndex';

//
// State

export const defaultState = {
  isSaving: false,
  saveError: null,
  isDeleting: false,
  deleteError: null,
  sortKey: 'sortNameLastFirst',
  sortDirection: sortDirections.ASCENDING,
  secondarySortKey: 'sortNameLastFirst',
  secondarySortDirection: sortDirections.ASCENDING,
  view: 'posters',

  posterOptions: {
    detailedProgressBar: false,
    size: 'large',
    showTitle: 'lastFirst',
    showMonitored: true,
    showQualityProfile: true,
    showResearcherCitations: true,
    showResearcherHIndex: false,
    showResearcherI10Index: false,
    showResearcherInstitution: false,
    showSearchAction: false
  },

  overviewOptions: {
    showTitle: 'lastFirst',
    detailedProgressBar: false,
    size: 'medium',
    showMonitored: true,
    showQualityProfile: true,
    showLastWork: false,
    showAdded: false,
    showWorkCount: true,
    showResearcherCitations: true,
    showResearcherHIndex: false,
    showResearcherI10Index: false,
    showResearcherInstitution: false,
    showPath: false,
    showSizeOnDisk: false,
    showSearchAction: false
  },

  tableOptions: {
    showTitle: 'lastFirst',
    showBanners: false,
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
      name: 'sortName',
      label: () => translate('ResearcherName'),
      isSortable: true,
      isVisible: true,
      isModifiable: false
    },
    {
      name: 'qualityProfileId',
      label: 'Quality Profile',
      isSortable: true,
      isVisible: true
    },
    {
      name: 'metadataProfileId',
      label: 'Metadata Profile',
      isSortable: true,
      isVisible: false
    },
    {
      name: 'nextWork',
      label: () => translate('NextWork'),
      isSortable: true,
      isVisible: true
    },
    {
      name: 'lastWork',
      label: () => translate('LastWork'),
      isSortable: true,
      isVisible: false
    },
    {
      name: 'added',
      label: 'Added',
      isSortable: true,
      isVisible: false
    },
    {
      name: 'workProgress',
      label: () => translate('Books'),
      isSortable: true,
      isVisible: true
    },
    ...researcherStatColumns(),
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
    ...researcherStatSortPredicates,

    workProgress: function(item) {
      const { statistics = {} } = item;

      const {
        workCount = 0,
        workFileCount
      } = statistics;

      const progress = workCount ? workFileCount / workCount * 100 : 100;

      return progress + workCount / 1000000;
    },

    nextWork: function(item) {
      if (item.nextWork) {
        return item.nextWork.releaseDate;
      }
      return '1/1/1000';
    },

    lastWork: function(item) {
      if (item.lastWork) {
        return item.lastWork.releaseDate;
      }
      return '1/1/1000';
    },

    workCount: function(item) {
      const { statistics = {} } = item;

      return statistics.workCount || 0;
    }
  },

  selectedFilterKey: 'all',

  filters,

  filterPredicates: {
    ...filterPredicates,
    ...researcherStatFilterPredicates,

    workProgress: function(item, filterValue, type) {
      const { statistics = {} } = item;

      const {
        workCount = 0,
        workFileCount
      } = statistics;

      const progress = workCount ?
        workFileCount / workCount * 100 :
        100;

      const predicate = filterTypePredicates[type];

      return predicate(progress, filterValue);
    }
  },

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
      name: 'nextWork',
      label: () => translate('NextWork'),
      type: filterBuilderTypes.DATE,
      valueType: filterBuilderValueTypes.DATE
    },
    {
      name: 'lastWork',
      label: () => translate('LastWork'),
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
      name: 'workCount',
      label: () => translate('WorkCount'),
      type: filterBuilderTypes.NUMBER
    },
    {
      name: 'workProgress',
      label: () => translate('WorkProgress'),
      type: filterBuilderTypes.NUMBER
    },
    ...researcherStatFilterBuilderProps,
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
        const tagList = items.reduce((acc, researcher) => {
          researcher.genres.forEach((genre) => {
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
  'researcherIndex.sortKey',
  'researcherIndex.sortDirection',
  'researcherIndex.selectedFilterKey',
  'researcherIndex.customFilters',
  'researcherIndex.view',
  'researcherIndex.columns',
  'researcherIndex.posterOptions',
  'researcherIndex.bannerOptions',
  'researcherIndex.overviewOptions',
  'researcherIndex.tableOptions'
];

//
// Actions Types

export const SET_RESEARCHER_SORT = 'researcherIndex/setResearcherSort';
export const SET_RESEARCHER_FILTER = 'researcherIndex/setResearcherFilter';
export const SET_RESEARCHER_VIEW = 'researcherIndex/setResearcherView';
export const SET_RESEARCHER_TABLE_OPTION = 'researcherIndex/setResearcherTableOption';
export const SET_RESEARCHER_POSTER_OPTION = 'researcherIndex/setResearcherPosterOption';
export const SET_RESEARCHER_BANNER_OPTION = 'researcherIndex/setResearcherBannerOption';
export const SET_RESEARCHER_OVERVIEW_OPTION = 'researcherIndex/setResearcherOverviewOption';
export const SAVE_RESEARCHER_EDITOR = 'researcherIndex/saveResearcherEditor';
export const BULK_DELETE_RESEARCHER = 'researcherIndex/bulkDeleteResearcher';

//
// Action Creators

export const setResearcherSort = createAction(SET_RESEARCHER_SORT);
export const setResearcherFilter = createAction(SET_RESEARCHER_FILTER);
export const setResearcherView = createAction(SET_RESEARCHER_VIEW);
export const setResearcherTableOption = createAction(SET_RESEARCHER_TABLE_OPTION);
export const setResearcherPosterOption = createAction(SET_RESEARCHER_POSTER_OPTION);
export const setResearcherBannerOption = createAction(SET_RESEARCHER_BANNER_OPTION);
export const setResearcherOverviewOption = createAction(SET_RESEARCHER_OVERVIEW_OPTION);
export const saveResearcherEditor = createThunk(SAVE_RESEARCHER_EDITOR);
export const bulkDeleteResearcher = createThunk(BULK_DELETE_RESEARCHER);

//
// Action Handlers

export const actionHandlers = handleThunks({
  [SAVE_RESEARCHER_EDITOR]: function(getState, payload, dispatch) {
    dispatch(set({
      section,
      isSaving: true
    }));

    const promise = createAjaxRequest({
      url: '/researcher/editor',
      method: 'PUT',
      data: JSON.stringify(payload),
      dataType: 'json'
    }).request;

    promise.done((data) => {
      dispatch(batchActions([
        ...data.map((researcher) => {
          return updateItem({
            id: researcher.id,
            section: 'researchers',
            ...researcher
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

  [BULK_DELETE_RESEARCHER]: function(getState, payload, dispatch) {
    dispatch(set({
      section,
      isDeleting: true
    }));

    const promise = createAjaxRequest({
      url: '/researcher/editor',
      method: 'DELETE',
      data: JSON.stringify(payload),
      dataType: 'json'
    }).request;

    promise.done(() => {
      // SignaR will take care of removing the researcher from the collection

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

  [SET_RESEARCHER_SORT]: createSetClientSideCollectionSortReducer(section),
  [SET_RESEARCHER_FILTER]: createSetClientSideCollectionFilterReducer(section),

  [SET_RESEARCHER_VIEW]: function(state, { payload }) {
    return Object.assign({}, state, { view: payload.view });
  },

  [SET_RESEARCHER_TABLE_OPTION]: createSetTableOptionReducer(section),

  [SET_RESEARCHER_POSTER_OPTION]: function(state, { payload }) {
    const posterOptions = state.posterOptions;

    return {
      ...state,
      posterOptions: {
        ...posterOptions,
        ...payload
      }
    };
  },

  [SET_RESEARCHER_BANNER_OPTION]: function(state, { payload }) {
    const bannerOptions = state.bannerOptions;

    return {
      ...state,
      bannerOptions: {
        ...bannerOptions,
        ...payload
      }
    };
  },

  [SET_RESEARCHER_OVERVIEW_OPTION]: function(state, { payload }) {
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
