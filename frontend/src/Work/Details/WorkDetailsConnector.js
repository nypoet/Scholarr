/* eslint max-params: 0 */
import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { executeCommand } from 'Store/Actions/commandActions';
import { cancelFetchReleases, clearReleases } from 'Store/Actions/releaseActions';
import { clearVersions, fetchVersions } from 'Store/Actions/versionActions';
import { toggleWorksMonitored } from 'Store/Actions/workActions';
import { clearWorkFiles, fetchWorkFiles } from 'Store/Actions/workFileActions';
import createAllResearcherSelector from 'Store/Selectors/createAllResearchersSelector';
import createCommandsSelector from 'Store/Selectors/createCommandsSelector';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import { registerPagePopulator, unregisterPagePopulator } from 'Utilities/pagePopulator';
import { defaultDesign } from 'Work/cardDesign';
import WorkDetails from './WorkDetails';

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
    selectWorkFiles,
    (state) => state.works,
    (state) => state.versions,
    createAllResearcherSelector(),
    createCommandsSelector(),
    createUISettingsSelector(),
    createDimensionsSelector(),
    (titleSlug, workFiles, works, versions, researchers, commands, uiSettings, dimensions) => {
      const work = works.items.find((b) => b.titleSlug === titleSlug);
      const researcher = researchers.find((a) => a.id === work.researcherId);
      const sortedWorks = works.items.filter((b) => b.researcherId === work.researcherId);
      sortedWorks.sort((a, b) => ((a.releaseDate > b.releaseDate) ? 1 : -1));
      const workIndex = sortedWorks.findIndex((b) => b.id === work.id);

      if (!work) {
        return {};
      }

      const {
        isWorkFilesFetching,
        isWorkFilesPopulated,
        workFilesError,
        hasWorkFiles
      } = workFiles;

      const previousWork = sortedWorks[workIndex - 1] || _.last(sortedWorks);
      const nextWork = sortedWorks[workIndex + 1] || _.first(sortedWorks);
      const isRefreshingCommand = findCommand(commands, { name: commandNames.REFRESH_WORK });
      const isRefreshing = (
        isCommandExecuting(isRefreshingCommand) &&
        isRefreshingCommand.body.workId === work.id
      );
      const isSearchingCommand = findCommand(commands, { name: commandNames.WORK_SEARCH });
      const isSearching = (
        isCommandExecuting(isSearchingCommand) &&
        isSearchingCommand.body.workIds.indexOf(work.id) > -1
      );
      const isRenamingFiles = isCommandExecuting(findCommand(commands, { name: commandNames.RENAME_FILES, researcherId: researcher.id }));
      const isRenamingResearcherCommand = findCommand(commands, { name: commandNames.RENAME_RESEARCHER });
      const isRenamingResearcher = (
        isCommandExecuting(isRenamingResearcherCommand) &&
        isRenamingResearcherCommand.body.researcherIds.indexOf(researcher.id) > -1
      );

      const isFetching = isWorkFilesFetching || versions.isFetching;
      const isPopulated = isWorkFilesPopulated && versions.isPopulated;

      return {
        ...work,
        shortDateFormat: uiSettings.shortDateFormat,
        researcher,
        isRefreshing,
        isSearching,
        isRenamingFiles,
        isRenamingResearcher,
        isFetching,
        isPopulated,
        workFilesError,
        hasWorkFiles,
        // Only the First page card shows a figure
        canChooseFigure: hasWorkFiles && uiSettings.showFiguresOnCards && uiSettings.paperCardDesign === defaultDesign,
        versionCount: versions.items.filter((e) => e.workId === work.id).length,
        previousWork,
        nextWork,
        isSmallScreen: dimensions.isSmallScreen
      };
    }
  );
}

const mapDispatchToProps = {
  executeCommand,
  fetchWorkFiles,
  clearWorkFiles,
  fetchVersions,
  clearVersions,
  clearReleases,
  cancelFetchReleases,
  toggleWorksMonitored
};

function getMonitoredVersions(props) {
  return _.map(_.filter(props.versions, { monitored: true }), 'id').sort();
}

class WorkDetailsConnector extends Component {

  componentDidMount() {
    registerPagePopulator(this.populate);
    this.populate();
  }

  componentDidUpdate(prevProps) {
    const {
      id,
      anyReleaseOk,
      isRenamingFiles,
      isRenamingResearcher,
      mergedPreprints
    } = this.props;

    if (
      (prevProps.isRenamingFiles && !isRenamingFiles) ||
      (prevProps.isRenamingResearcher && !isRenamingResearcher) ||
      !_.isEqual(getMonitoredVersions(prevProps), getMonitoredVersions(this.props)) ||
      (prevProps.anyReleaseOk === false && anyReleaseOk === true) ||
      (prevProps.id === id && prevProps.mergedPreprints?.length !== mergedPreprints?.length)
    ) {
      this.unpopulate();
      this.populate();
    }

    // If the id has changed we need to clear the work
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
    const workId = this.props.id;

    this.props.fetchWorkFiles({ workId });
    this.props.fetchVersions({ workId });
  };

  unpopulate = () => {
    this.props.cancelFetchReleases();
    this.props.clearReleases();
    this.props.clearWorkFiles();
    this.props.clearVersions();
  };

  //
  // Listeners

  onMonitorTogglePress = (monitored) => {
    this.props.toggleWorksMonitored({
      workIds: [this.props.id],
      monitored
    });
  };

  onRefreshPress = () => {
    this.props.executeCommand({
      name: commandNames.REFRESH_WORK,
      workId: this.props.id
    });
  };

  onSearchPress = () => {
    this.props.executeCommand({
      name: commandNames.WORK_SEARCH,
      workIds: [this.props.id]
    });
  };

  //
  // Render

  render() {
    return (
      <WorkDetails
        {...this.props}
        onMonitorTogglePress={this.onMonitorTogglePress}
        onRefreshPress={this.onRefreshPress}
        onSearchPress={this.onSearchPress}
      />
    );
  }
}

WorkDetailsConnector.propTypes = {
  id: PropTypes.number,
  anyReleaseOk: PropTypes.bool,
  isRenamingFiles: PropTypes.bool.isRequired,
  isRenamingResearcher: PropTypes.bool.isRequired,
  mergedPreprints: PropTypes.arrayOf(PropTypes.object),
  isWorkFetching: PropTypes.bool,
  isWorkPopulated: PropTypes.bool,
  titleSlug: PropTypes.string.isRequired,
  fetchWorkFiles: PropTypes.func.isRequired,
  clearWorkFiles: PropTypes.func.isRequired,
  fetchVersions: PropTypes.func.isRequired,
  clearVersions: PropTypes.func.isRequired,
  clearReleases: PropTypes.func.isRequired,
  cancelFetchReleases: PropTypes.func.isRequired,
  toggleWorksMonitored: PropTypes.func.isRequired,
  executeCommand: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(WorkDetailsConnector);
