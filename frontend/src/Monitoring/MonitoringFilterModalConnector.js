import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import FilterModal from 'Components/Filter/FilterModal';
import { setMonitoringFilter } from 'Store/Actions/monitoringActions';

function createMapStateToProps() {
  return createSelector(
    (state) => state.researchers.items,
    (state) => state.monitoring.filterBuilderProps,
    (sectionItems, filterBuilderProps) => {
      return {
        sectionItems,
        filterBuilderProps,
        customFilterType: 'monitoring'
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchSetFilter: setMonitoringFilter
};

export default connect(createMapStateToProps, mapDispatchToProps)(FilterModal);
