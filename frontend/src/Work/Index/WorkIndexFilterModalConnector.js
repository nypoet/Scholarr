import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import FilterModal from 'Components/Filter/FilterModal';
import { setWorkFilter } from 'Store/Actions/workIndexActions';

function createMapStateToProps() {
  return createSelector(
    (state) => state.works.items,
    (state) => state.workIndex.filterBuilderProps,
    (sectionItems, filterBuilderProps) => {
      return {
        sectionItems,
        filterBuilderProps,
        customFilterType: 'workIndex'
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchSetFilter: setWorkFilter
};

export default connect(createMapStateToProps, mapDispatchToProps)(FilterModal);
