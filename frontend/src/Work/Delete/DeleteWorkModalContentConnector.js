import { push } from 'connected-react-router';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { deleteWork } from 'Store/Actions/workActions';
import createWorkSelector from 'Store/Selectors/createWorkSelector';
import DeleteWorkModalContent from './DeleteWorkModalContent';

function createMapStateToProps() {
  return createSelector(
    createWorkSelector(),
    (work) => {
      return work;
    }
  );
}

const mapDispatchToProps = {
  push,
  deleteWork
};

class DeleteWorkModalContentConnector extends Component {

  //
  // Listeners

  onDeletePress = (deleteFiles, addImportListExclusion) => {
    this.props.deleteWork({
      id: this.props.workId,
      deleteFiles,
      addImportListExclusion
    });

    this.props.onModalClose(true);

    this.props.push(`${window.Scholarr.urlBase}/researcher/${this.props.researcherSlug}`);
  };

  //
  // Render

  render() {
    return (
      <DeleteWorkModalContent
        {...this.props}
        onDeletePress={this.onDeletePress}
      />
    );
  }
}

DeleteWorkModalContentConnector.propTypes = {
  workId: PropTypes.number.isRequired,
  researcherSlug: PropTypes.string.isRequired,
  push: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired,
  deleteWork: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(DeleteWorkModalContentConnector);
