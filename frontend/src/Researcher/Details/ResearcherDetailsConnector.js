/* eslint max-params: 0 */
import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { clearCollections, fetchCollections } from 'Store/Actions/collectionActions';
import { executeCommand } from 'Store/Actions/commandActions';
import { clearQueueDetails, fetchQueueDetails } from 'Store/Actions/queueActions';
import { cancelFetchReleases, clearReleases } from 'Store/Actions/releaseActions';
import { toggleResearcherMonitored } from 'Store/Actions/researcherActions';
import { clearWorkFiles, fetchWorkFiles } from 'Store/Actions/workFileActions';
import { saveWorkEditor } from 'Store/Actions/workIndexActions';
import createAllResearcherSelector from 'Store/Selectors/createAllResearchersSelector';
import createCommandsSelector from 'Store/Selectors/createCommandsSelector';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createSortedSectionSelector from 'Store/Selectors/createSortedSectionSelector';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import { registerPagePopulator, unregisterPagePopulator } from 'Utilities/pagePopulator';
import ResearcherDetails from './ResearcherDetails';

const selectWorks = createSelector(
  (state) => state.works,
  (state) => state.workIndex,
  (works, index) => {
    const {
      items,
      isFetching,
      isPopulated,
      error
    } = works;

    const {
      isSaving,
      saveError,
      isDeleting,
      deleteError
    } = index;

    const hasWorks = !!items.length;
    const hasMonitoredWorks = items.some((e) => e.monitored);

    return {
      isWorksFetching: isFetching,
      isWorksPopulated: isPopulated,
      worksError: error,
      hasWorks,
      hasMonitoredWorks,
      isSaving,
      saveError,
      isDeleting,
      deleteError
    };
  }
);

const selectCollection = createSelector(
  createSortedSectionSelector('collections', (a, b) => a.title.localeCompare(b.title)),
  (state) => state.collections,
  (collections) => {
    const {
      items,
      isFetching,
      isPopulated,
      error
    } = collections;

    const hasCollection = !!items.length;

    return {
      isCollectionFetching: isFetching,
      isCollectionPopulated: isPopulated,
      collectionError: error,
      hasCollection,
      collections: collections.items
    };
  }
);

const selectWorkFiles = createSelector(
  (state) => state.workFiles,
  (workFiles) => {
    const {
      items,
      isFetching,
      isPopulated,
      error
    } = workFiles;

    const hasWorkFiles = !!items.length;

    return {
      isWorkFilesFetching: isFetching,
      isWorkFilesPopulated: isPopulated,
      workFilesError: error,
      hasWorkFiles
    };
  }
);

function createMapStateToProps() {
  return createSelector(
    (state, { titleSlug }) => titleSlug,
    selectWorks,
    selectCollection,
    selectWorkFiles,
    createAllResearcherSelector(),
    createCommandsSelector(),
    createDimensionsSelector(),
    (titleSlug, works, collections, workFiles, allResearchers, commands, dimensions) => {
      const sortedResearcher = _.orderBy(allResearchers, 'sortNameLastFirst');
      const researcherIndex = _.findIndex(sortedResearcher, { titleSlug });
      const researcher = sortedResearcher[researcherIndex];

      if (!researcher) {
        return {};
      }

      const {
        isWorksFetching,
        isWorksPopulated,
        worksError,
        hasWorks,
        hasMonitoredWorks,
        isSaving,
        saveError,
        isDeleting,
        deleteError
      } = works;

      const {
        isCollectionFetching,
        isCollectionPopulated,
        collectionError,
        hasCollection,
        collections: collectionItems
      } = collections;

      const {
        isWorkFilesFetching,
        isWorkFilesPopulated,
        workFilesError,
        hasWorkFiles
      } = workFiles;

      const previousResearcher = sortedResearcher[researcherIndex - 1] || _.last(sortedResearcher);
      const nextResearcher = sortedResearcher[researcherIndex + 1] || _.first(sortedResearcher);
      const isResearcherRefreshing = isCommandExecuting(findCommand(commands, { name: commandNames.REFRESH_RESEARCHER, researcherId: researcher.id }));
      const researcherRefreshingCommand = findCommand(commands, { name: commandNames.REFRESH_RESEARCHER });
      const allResearcherRefreshing = (
        isCommandExecuting(researcherRefreshingCommand) &&
        !researcherRefreshingCommand.body.researcherId
      );
      const isRefreshing = isResearcherRefreshing || allResearcherRefreshing;
      const isSearching = isCommandExecuting(findCommand(commands, { name: commandNames.RESEARCHER_SEARCH, researcherId: researcher.id }));
      const isRenamingFiles = isCommandExecuting(findCommand(commands, { name: commandNames.RENAME_FILES, researcherId: researcher.id }));
      const isRenamingResearcherCommand = findCommand(commands, { name: commandNames.RENAME_RESEARCHER });
      const isRenamingResearcher = (
        isCommandExecuting(isRenamingResearcherCommand) &&
        isRenamingResearcherCommand.body.researcherIds.indexOf(researcher.id) > -1
      );

      const isFetching = isWorksFetching || isCollectionFetching || isWorkFilesFetching;
      const isPopulated = isWorksPopulated && isCollectionPopulated && isWorkFilesPopulated;

      const alternateTitles = _.reduce(researcher.alternateTitles, (acc, alternateTitle) => {
        if ((alternateTitle.seasonNumber === -1 || alternateTitle.seasonNumber === undefined) &&
            (alternateTitle.sceneSeasonNumber === -1 || alternateTitle.sceneSeasonNumber === undefined)) {
          acc.push(alternateTitle.title);
        }

        return acc;
      }, []);

      return {
        ...researcher,
        alternateTitles,
        isResearcherRefreshing,
        allResearcherRefreshing,
        isRefreshing,
        isSearching,
        isRenamingFiles,
        isRenamingResearcher,
        isFetching,
        isPopulated,
        worksError,
        isSaving,
        saveError,
        isDeleting,
        deleteError,
        collectionError,
        workFilesError,
        hasWorks,
        hasMonitoredWorks,
        hasCollection,
        collections: collectionItems,
        hasWorkFiles,
        previousResearcher,
        nextResearcher,
        isSmallScreen: dimensions.isSmallScreen
      };
    }
  );
}

const mapDispatchToProps = {
  fetchCollections,
  clearCollections,
  saveWorkEditor,
  fetchWorkFiles,
  clearWorkFiles,
  toggleResearcherMonitored,
  fetchQueueDetails,
  clearQueueDetails,
  clearReleases,
  cancelFetchReleases,
  executeCommand
};

class ResearcherDetailsConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    registerPagePopulator(this.populate);
    this.populate();
  }

  componentDidUpdate(prevProps) {
    const {
      id,
      isResearcherRefreshing,
      allResearcherRefreshing,
      isRenamingFiles,
      isRenamingResearcher
    } = this.props;

    if (
      (prevProps.isResearcherRefreshing && !isResearcherRefreshing) ||
      (prevProps.allResearcherRefreshing && !allResearcherRefreshing) ||
      (prevProps.isRenamingFiles && !isRenamingFiles) ||
      (prevProps.isRenamingResearcher && !isRenamingResearcher)
    ) {
      this.populate();
    }

    // If the id has changed we need to clear the works
    // files and fetch from the server.

    if (prevProps.id !== id) {
      this.unpopulate();
      this.populate();
    }
  }

  componentWillUnmount() {
    unregisterPagePopulator(this.populate);
    this.unpopulate();
  }

  //
  // Control

  populate = () => {
    const researcherId = this.props.id;

    this.props.fetchCollections({ researcherId });
    this.props.fetchWorkFiles({ researcherId });
    this.props.fetchQueueDetails({ researcherId });
  };

  unpopulate = () => {
    this.props.cancelFetchReleases();
    this.props.clearCollections();
    this.props.clearWorkFiles();
    this.props.clearQueueDetails();
    this.props.clearReleases();
  };

  //
  // Listeners

  onMonitorTogglePress = (monitored) => {
    this.props.toggleResearcherMonitored({
      researcherId: this.props.id,
      monitored
    });
  };

  onRefreshPress = () => {
    this.props.executeCommand({
      name: commandNames.REFRESH_RESEARCHER,
      researcherId: this.props.id
    });
  };

  onSearchPress = () => {
    this.props.executeCommand({
      name: commandNames.RESEARCHER_SEARCH,
      researcherId: this.props.id
    });
  };

  onSaveSelected = (payload) => {
    this.props.saveWorkEditor(payload);
  };

  //
  // Render

  render() {
    return (
      <ResearcherDetails
        {...this.props}
        onMonitorTogglePress={this.onMonitorTogglePress}
        onRefreshPress={this.onRefreshPress}
        onSearchPress={this.onSearchPress}
        onSaveSelected={this.onSaveSelected}
      />
    );
  }
}

ResearcherDetailsConnector.propTypes = {
  id: PropTypes.number.isRequired,
  titleSlug: PropTypes.string.isRequired,
  isResearcherRefreshing: PropTypes.bool.isRequired,
  allResearcherRefreshing: PropTypes.bool.isRequired,
  isRefreshing: PropTypes.bool.isRequired,
  isRenamingFiles: PropTypes.bool.isRequired,
  isRenamingResearcher: PropTypes.bool.isRequired,
  fetchCollections: PropTypes.func.isRequired,
  clearCollections: PropTypes.func.isRequired,
  saveWorkEditor: PropTypes.func.isRequired,
  fetchWorkFiles: PropTypes.func.isRequired,
  clearWorkFiles: PropTypes.func.isRequired,
  toggleResearcherMonitored: PropTypes.func.isRequired,
  fetchQueueDetails: PropTypes.func.isRequired,
  clearQueueDetails: PropTypes.func.isRequired,
  clearReleases: PropTypes.func.isRequired,
  cancelFetchReleases: PropTypes.func.isRequired,
  executeCommand: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(ResearcherDetailsConnector);
