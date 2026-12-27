/* eslint max-params: 0 */
import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { toggleResearcherMonitored } from 'Store/Actions/researcherActions';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import ResearcherDetailsHeader from './ResearcherDetailsHeader';

function createMapStateToProps() {
  return createSelector(
    (state) => state.researchers,
    createResearcherSelector(),
    createDimensionsSelector(),
    createUISettingsSelector(),
    (researchers, researcher, dimensions, uiSettings) => {
      const alternateTitles = _.reduce(researcher.alternateTitles, (acc, alternateTitle) => {
        if ((alternateTitle.seasonNumber === -1 || alternateTitle.seasonNumber === undefined) &&
            (alternateTitle.sceneSeasonNumber === -1 || alternateTitle.sceneSeasonNumber === undefined)) {
          acc.push(alternateTitle.title);
        }

        return acc;
      }, []);

      return {
        ...researcher,
        isSaving: researchers.isSaving,
        alternateTitles,
        isSmallScreen: dimensions.isSmallScreen,
        uiSettings
      };
    }
  );
}

const mapDispatchToProps = {
  toggleResearcherMonitored
};

class ResearcherDetailsHeaderConnector extends Component {

  //
  // Listeners

  onMonitorTogglePress = (monitored) => {
    this.props.toggleResearcherMonitored({
      researcherId: this.props.researcherId,
      monitored
    });
  };

  //
  // Render

  render() {
    return (
      <ResearcherDetailsHeader
        {...this.props}
        onMonitorTogglePress={this.onMonitorTogglePress}
      />
    );
  }
}

ResearcherDetailsHeaderConnector.propTypes = {
  researcherId: PropTypes.number.isRequired,
  toggleResearcherMonitored: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(ResearcherDetailsHeaderConnector);
