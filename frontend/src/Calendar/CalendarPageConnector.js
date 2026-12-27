import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import withCurrentPage from 'Components/withCurrentPage';
import { searchMissing, setCalendarDaysCount, setCalendarFilter } from 'Store/Actions/calendarActions';
import createCommandsSelector from 'Store/Selectors/createCommandsSelector';
import createResearcherCountSelector from 'Store/Selectors/createResearcherCountSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import { isCommandExecuting } from 'Utilities/Command';
import CalendarPage from './CalendarPage';
import getMissingWorkIds from './getMissingWorkIds';

function createMissingWorkIdsSelector() {
  return createSelector(
    (state) => state.calendar.start,
    (state) => state.calendar.end,
    (state) => state.calendar.items,
    (state) => state.researchers.items,
    (state) => state.queue.details.items,
    (start, end, works, researchers, queueDetails) => getMissingWorkIds({ start, end, works, researchers, queueDetails })
  );
}

function createIsSearchingSelector() {
  return createSelector(
    (state) => state.calendar.searchMissingCommandId,
    createCommandsSelector(),
    (searchMissingCommandId, commands) => {
      if (searchMissingCommandId == null) {
        return false;
      }

      return isCommandExecuting(commands.find((command) => {
        return command.id === searchMissingCommandId;
      }));
    }
  );
}

function createMapStateToProps() {
  return createSelector(
    (state) => state.calendar.selectedFilterKey,
    (state) => state.calendar.filters,
    createResearcherCountSelector(),
    createUISettingsSelector(),
    createMissingWorkIdsSelector(),
    createIsSearchingSelector(),
    (
      selectedFilterKey,
      filters,
      researcherCount,
      uiSettings,
      missingWorkIds,
      isSearchingForMissing
    ) => {
      return {
        selectedFilterKey,
        filters,
        colorImpairedMode: uiSettings.enableColorImpairedMode,
        hasResearcher: !!researcherCount.count,
        researcherError: researcherCount.error,
        researcherIsFetching: researcherCount.isFetching,
        researcherIsPopulated: researcherCount.isPopulated,
        missingWorkIds,
        isSearchingForMissing
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onSearchMissingPress(workIds) {
      dispatch(searchMissing({ workIds }));
    },
    onDaysCountChange(dayCount) {
      dispatch(setCalendarDaysCount({ dayCount }));
    },

    onFilterSelect(selectedFilterKey) {
      dispatch(setCalendarFilter({ selectedFilterKey }));
    }
  };
}

export default withCurrentPage(
  connect(createMapStateToProps, createMapDispatchToProps)(CalendarPage)
);
