import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { deleteResearcher } from 'Store/Actions/researcherActions';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import DeleteResearcherModalContent from './DeleteResearcherModalContent';
import { handovers } from './handover';

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    (state) => state.researchers.items,
    (state) => state.works.items,
    (researcher, researchers, works) => {
      return {
        ...researcher,
        handovers: researcher ? handovers(works, researchers, [researcher.id]) : []
      };
    }
  );
}

const mapDispatchToProps = {
  deleteResearcher
};

class DeleteResearcherModalContentConnector extends Component {

  //
  // Listeners

  onDeletePress = (deleteFiles, addImportListExclusion) => {
    this.props.deleteResearcher({
      id: this.props.researcherId,
      deleteFiles,
      addImportListExclusion
    });

    this.props.onModalClose(true);
  };

  //
  // Render

  render() {
    return (
      <DeleteResearcherModalContent
        {...this.props}
        onDeletePress={this.onDeletePress}
      />
    );
  }
}

DeleteResearcherModalContentConnector.propTypes = {
  researcherId: PropTypes.number.isRequired,
  onModalClose: PropTypes.func.isRequired,
  deleteResearcher: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(DeleteResearcherModalContentConnector);
