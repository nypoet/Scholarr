import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import FilterModal from 'Components/Filter/FilterModal';
import { setResearcherFilter } from 'Store/Actions/researcherIndexActions';

function createMapStateToProps() {
  return createSelector(
    (state) => state.researchers.items,
    (state) => state.researcherIndex.filterBuilderProps,
    (sectionItems, filterBuilderProps) => {
      return {
        sectionItems,
        filterBuilderProps,
        customFilterType: 'researcherIndex'
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchSetFilter: setResearcherFilter
};

export default connect(createMapStateToProps, mapDispatchToProps)(FilterModal);
