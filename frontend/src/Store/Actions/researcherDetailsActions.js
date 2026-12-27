import { createAction } from 'redux-actions';
import { sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import translate from 'Utilities/String/translate';
import { isWorkOf } from 'Work/workAuthors';
import { set } from './baseActions';
import createHandleActions from './Creators/createHandleActions';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';
import { filterPredicates, sortPredicates } from './workActions';

//
// Variables

export const section = 'researcherDetails';

//
// State

export const defaultState = {
  sortKey: 'releaseDate',
  sortDirection: sortDirections.DESCENDING,
  secondarySortKey: 'releaseDate',
  secondarySortDirection: sortDirections.DESCENDING,

  selectedFilterKey: 'researcherId',

  sortPredicates: {
    ...sortPredicates
  },

  filters: [
    {
      key: 'researcherId',
      label: () => translate('Author'),
      filters: [
        {
          key: 'researcher',
          value: { id: 0 }
        }
      ]
    }
  ],

  filterPredicates: {
    ...filterPredicates,
    researcher: isWorkOf
  }

};

export const persistState = [
  'researcherDetails.sortKey',
  'researcherDetails.sortDirection'
];

//
// Actions Types

export const SET_RESEARCHER_DETAILS_SORT = 'researcherIndex/setResearcherDetailsSort';
export const SET_RESEARCHER_DETAILS_ID = 'researcherIndex/setResearcherDetailsId';

//
// Action Creators

export const setResearcherDetailsSort = createAction(SET_RESEARCHER_DETAILS_SORT);
export const setResearcherDetailsId = createThunk(SET_RESEARCHER_DETAILS_ID);

//
// Action Handlers

export const actionHandlers = handleThunks({
  [SET_RESEARCHER_DETAILS_ID]: function(getState, payload, dispatch) {
    const {
      researcherId
    } = payload;

    const { foreignResearcherId } = getState().researchers.items.find((a) => a.id === researcherId) ?? {};

    dispatch(set({
      section,
      filters: [
        {
          key: 'researcherId',
          label: () => translate('Author'),
          filters: [
            {
              key: 'researcher',
              value: { id: researcherId, foreignResearcherId }
            }
          ]
        }
      ]
    }));
  }
});

//
// Reducers

export const reducers = createHandleActions({

  [SET_RESEARCHER_DETAILS_SORT]: createSetClientSideCollectionSortReducer(section)

}, defaultState, section);
