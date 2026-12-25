import { createAction } from 'redux-actions';
import { isWorkOf } from 'Book/workAuthors';
import { sortDirections } from 'Helpers/Props';
import { createThunk, handleThunks } from 'Store/thunks';
import translate from 'Utilities/String/translate';
import { set } from './baseActions';
import { filterPredicates, sortPredicates } from './bookActions';
import createHandleActions from './Creators/createHandleActions';
import createSetClientSideCollectionSortReducer from './Creators/Reducers/createSetClientSideCollectionSortReducer';

//
// Variables

export const section = 'authorDetails';

//
// State

export const defaultState = {
  sortKey: 'releaseDate',
  sortDirection: sortDirections.DESCENDING,
  secondarySortKey: 'releaseDate',
  secondarySortDirection: sortDirections.DESCENDING,

  selectedFilterKey: 'authorId',

  sortPredicates: {
    ...sortPredicates
  },

  filters: [
    {
      key: 'authorId',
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
  'authorDetails.sortKey',
  'authorDetails.sortDirection'
];

//
// Actions Types

export const SET_AUTHOR_DETAILS_SORT = 'authorIndex/setAuthorDetailsSort';
export const SET_AUTHOR_DETAILS_ID = 'authorIndex/setAuthorDetailsId';

//
// Action Creators

export const setAuthorDetailsSort = createAction(SET_AUTHOR_DETAILS_SORT);
export const setAuthorDetailsId = createThunk(SET_AUTHOR_DETAILS_ID);

//
// Action Handlers

export const actionHandlers = handleThunks({
  [SET_AUTHOR_DETAILS_ID]: function(getState, payload, dispatch) {
    const {
      authorId
    } = payload;

    const { foreignAuthorId } = getState().authors.items.find((a) => a.id === authorId) ?? {};

    dispatch(set({
      section,
      filters: [
        {
          key: 'authorId',
          label: () => translate('Author'),
          filters: [
            {
              key: 'researcher',
              value: { id: authorId, foreignAuthorId }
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

  [SET_AUTHOR_DETAILS_SORT]: createSetClientSideCollectionSortReducer(section)

}, defaultState, section);
