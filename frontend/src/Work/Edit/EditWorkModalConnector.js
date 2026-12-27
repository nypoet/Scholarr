import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { clearPendingChanges } from 'Store/Actions/baseActions';
import EditWorkModal from './EditWorkModal';

const mapDispatchToProps = {
  clearPendingChanges
};

class EditWorkModalConnector extends Component {

  //
  // Listeners

  onModalClose = () => {
    this.props.clearPendingChanges({ section: 'works' });
    this.props.onModalClose();
  };

  //
  // Render

  render() {
    return (
      <EditWorkModal
        {...this.props}
        onModalClose={this.onModalClose}
      />
    );
  }
}

EditWorkModalConnector.propTypes = {
  onModalClose: PropTypes.func.isRequired,
  clearPendingChanges: PropTypes.func.isRequired
};

export default connect(undefined, mapDispatchToProps)(EditWorkModalConnector);
