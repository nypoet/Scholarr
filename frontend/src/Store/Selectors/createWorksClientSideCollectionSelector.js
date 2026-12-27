import _ from 'lodash';
import { createSelector } from 'reselect';
import filterCollection from 'Utilities/Array/filterCollection';
import sortCollection from 'Utilities/Array/sortCollection';
import createCustomFiltersSelector from './createCustomFiltersSelector';

function createWorksClientSideCollectionSelector(uiSection) {
  return createSelector(
    (state) => _.get(state, 'works'),
    (state) => _.get(state, 'researchers'),
    (state) => _.get(state, uiSection),
    createCustomFiltersSelector('works', uiSection),
    (workState, researcherState, uiSectionState = {}, customFilters) => {
      const state = Object.assign({}, workState, uiSectionState, { customFilters });

      const works = state.items;
      for (const work of works) {
        work.researcher = researcherState.items[researcherState.itemMap[work.researcherId]];
      }

      const filtered = filterCollection(works, state);
      const sorted = sortCollection(filtered, state);

      return {
        ...workState,
        ...uiSectionState,
        customFilters,
        items: sorted,
        totalItems: state.items.length
      };
    }
  );
}

export default createWorksClientSideCollectionSelector;
