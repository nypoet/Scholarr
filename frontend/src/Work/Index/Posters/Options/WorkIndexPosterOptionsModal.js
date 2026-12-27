import PropTypes from 'prop-types';
import React from 'react';
import Modal from 'Components/Modal/Modal';
import WorkIndexPosterOptionsModalContentConnector from './WorkIndexPosterOptionsModalContentConnector';

function WorkIndexPosterOptionsModal({ isOpen, onModalClose, ...otherProps }) {
  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onModalClose}
    >
      <WorkIndexPosterOptionsModalContentConnector
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

WorkIndexPosterOptionsModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default WorkIndexPosterOptionsModal;
