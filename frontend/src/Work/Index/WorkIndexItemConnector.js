/* eslint max-params: 0 */
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { executeCommand } from 'Store/Actions/commandActions';
import createExecutingCommandsSelector from 'Store/Selectors/createExecutingCommandsSelector';
import createWorkQualityProfileSelector from 'Store/Selectors/createWorkQualityProfileSelector';
import createWorkResearcherSelector from 'Store/Selectors/createWorkResearcherSelector';
import createWorkSelector from 'Store/Selectors/createWorkSelector';

function selectShowSearchAction() {
  return createSelector(
    (state) => state.workIndex,
    (workIndex) => {
      const view = workIndex.view;

      switch (view) {
        case 'posters':
          return workIndex.posterOptions.showSearchAction;
        case 'banners':
          return workIndex.bannerOptions.showSearchAction;
        case 'overview':
          return workIndex.overviewOptions.showSearchAction;
        default:
          return workIndex.tableOptions.showSearchAction;
      }
    }
  );
}

function createMapStateToProps() {
  return createSelector(
    createWorkSelector(),
    createWorkResearcherSelector(),
    createWorkQualityProfileSelector(),
    selectShowSearchAction(),
    createExecutingCommandsSelector(),
    (
      work,
      researcher,
      qualityProfile,
      showSearchAction,
      executingCommands
    ) => {

      // If a work is deleted this selector may fire before the parent
      // selectors, which will result in an undefined work, if that happens
      // we want to return early here and again in the render function to avoid
      // trying to show an work that has no information available.

      if (!work) {
        return {};
      }

      const isRefreshingWork = executingCommands.some((command) => {
        return (
          (command.name === commandNames.REFRESH_RESEARCHER &&
            command.body.researcherId === work.researcherId) ||
          (command.name === commandNames.REFRESH_WORK &&
            command.body.workId === work.id)
        );
      });

      const isSearchingWork = executingCommands.some((command) => {
        return (
          (command.name === commandNames.RESEARCHER_SEARCH &&
            command.body.researcherId === work.researcherId) ||
          (command.name === commandNames.WORK_SEARCH &&
            command.body.workIds.includes(work.id))
        );
      });

      return {
        ...work,
        researcher,
        qualityProfile,
        showSearchAction,
        isRefreshingWork,
        isSearchingWork
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchExecuteCommand: executeCommand
};

class WorkIndexItemConnector extends Component {

  //
  // Listeners

  onRefreshWorkPress = () => {
    this.props.dispatchExecuteCommand({
      name: commandNames.REFRESH_WORK,
      workId: this.props.id
    });
  };

  onSearchPress = () => {
    this.props.dispatchExecuteCommand({
      name: commandNames.WORK_SEARCH,
      workIds: [this.props.id]
    });
  };

  //
  // Render

  render() {
    const {
      id,
      component: ItemComponent,
      ...otherProps
    } = this.props;

    if (!id) {
      return null;
    }

    return (
      <ItemComponent
        {...otherProps}
        id={id}
        onRefreshWorkPress={this.onRefreshWorkPress}
        onSearchPress={this.onSearchPress}
      />
    );
  }
}

WorkIndexItemConnector.propTypes = {
  id: PropTypes.number,
  component: PropTypes.elementType.isRequired,
  dispatchExecuteCommand: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(WorkIndexItemConnector);
