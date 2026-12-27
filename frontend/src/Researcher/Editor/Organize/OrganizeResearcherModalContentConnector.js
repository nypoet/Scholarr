import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { executeCommand } from 'Store/Actions/commandActions';
import createAllResearcherSelector from 'Store/Selectors/createAllResearchersSelector';
import OrganizeResearcherModalContent from './OrganizeResearcherModalContent';

function createMapStateToProps() {
  return createSelector(
    (state, { researcherIds }) => researcherIds,
    createAllResearcherSelector(),
    (researcherIds, allResearchers) => {
      const researcher = _.intersectionWith(allResearchers, researcherIds, (s, id) => {
        return s.id === id;
      });

      const sortedResearcher = _.orderBy(researcher, 'sortName');
      const researcherNames = _.map(sortedResearcher, 'researcherName');

      return {
        researcherNames
      };
    }
  );
}

const mapDispatchToProps = {
  executeCommand
};

class OrganizeResearcherModalContentConnector extends Component {

  //
  // Listeners

  onOrganizeResearcherPress = () => {
    this.props.executeCommand({
      name: commandNames.RENAME_RESEARCHER,
      researcherIds: this.props.researcherIds
    });

    this.props.onModalClose(true);
  };

  //
  // Render

  render(props) {
    return (
      <OrganizeResearcherModalContent
        {...this.props}
        onOrganizeResearcherPress={this.onOrganizeResearcherPress}
      />
    );
  }
}

OrganizeResearcherModalContentConnector.propTypes = {
  researcherIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired,
  executeCommand: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(OrganizeResearcherModalContentConnector);
