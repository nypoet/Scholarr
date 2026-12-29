import PropTypes from 'prop-types';
import React from 'react';
import Modal from 'Components/Modal/Modal';
import SendToZoteroModalContent from './SendToZoteroModalContent';

function SendToZoteroModal({ isOpen, workIds, onModalClose }) {
  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onModalClose}
    >
      <SendToZoteroModalContent
        workIds={workIds}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

SendToZoteroModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default SendToZoteroModal;
