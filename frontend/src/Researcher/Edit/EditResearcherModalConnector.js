import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { clearPendingChanges } from 'Store/Actions/baseActions';
import EditResearcherModal from './EditResearcherModal';

const mapDispatchToProps = {
  clearPendingChanges
};

class EditResearcherModalConnector extends Component {

  //
  // Listeners

  onModalClose = () => {
    this.props.clearPendingChanges({ section: 'researcher' });
    this.props.onModalClose();
  };

  //
  // Render

  render() {
    return (
      <EditResearcherModal
        {...this.props}
        onModalClose={this.onModalClose}
      />
    );
  }
}

EditResearcherModalConnector.propTypes = {
  onModalClose: PropTypes.func.isRequired,
  clearPendingChanges: PropTypes.func.isRequired
};

export default connect(undefined, mapDispatchToProps)(EditResearcherModalConnector);
