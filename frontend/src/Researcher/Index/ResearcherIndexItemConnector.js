/* eslint max-params: 0 */
import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { executeCommand } from 'Store/Actions/commandActions';
import createExecutingCommandsSelector from 'Store/Selectors/createExecutingCommandsSelector';
import createResearcherMetadataProfileSelector from 'Store/Selectors/createResearcherMetadataProfileSelector';
import createResearcherQualityProfileSelector from 'Store/Selectors/createResearcherQualityProfileSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';

function selectShowSearchAction() {
  return createSelector(
    (state) => state.researcherIndex,
    (researcherIndex) => {
      const view = researcherIndex.view;

      switch (view) {
        case 'posters':
          return researcherIndex.posterOptions.showSearchAction;
        case 'banners':
          return researcherIndex.bannerOptions.showSearchAction;
        case 'overview':
          return researcherIndex.overviewOptions.showSearchAction;
        default:
          return researcherIndex.tableOptions.showSearchAction;
      }
    }
  );
}

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    createResearcherQualityProfileSelector(),
    createResearcherMetadataProfileSelector(),
    selectShowSearchAction(),
    createExecutingCommandsSelector(),
    (
      researcher,
      qualityProfile,
      metadataProfile,
      showSearchAction,
      executingCommands
    ) => {

      // If an researcher is deleted this selector may fire before the parent
      // selectors, which will result in an undefined researcher, if that happens
      // we want to return early here and again in the render function to avoid
      // trying to show an researcher that has no information available.

      if (!researcher) {
        return {};
      }

      const isRefreshingResearcher = executingCommands.some((command) => {
        return (
          command.name === commandNames.REFRESH_RESEARCHER &&
          command.body.researcherId === researcher.id
        );
      });

      const isSearchingResearcher = executingCommands.some((command) => {
        return (
          command.name === commandNames.RESEARCHER_SEARCH &&
          command.body.researcherId === researcher.id
        );
      });

      const latestWork = _.maxBy(researcher.works, (work) => work.releaseDate);

      return {
        ...researcher,
        qualityProfile,
        metadataProfile,
        latestWork,
        showSearchAction,
        isRefreshingResearcher,
        isSearchingResearcher
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchExecuteCommand: executeCommand
};

class ResearcherIndexItemConnector extends Component {

  //
  // Listeners

  onRefreshResearcherPress = () => {
    this.props.dispatchExecuteCommand({
      name: commandNames.REFRESH_RESEARCHER,
      researcherId: this.props.id
    });
  };

  onSearchPress = () => {
    this.props.dispatchExecuteCommand({
      name: commandNames.RESEARCHER_SEARCH,
      researcherId: this.props.id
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
        onRefreshResearcherPress={this.onRefreshResearcherPress}
        onSearchPress={this.onSearchPress}
      />
    );
  }
}

ResearcherIndexItemConnector.propTypes = {
  id: PropTypes.number,
  component: PropTypes.elementType.isRequired,
  dispatchExecuteCommand: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(ResearcherIndexItemConnector);
