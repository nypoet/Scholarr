import PropTypes from 'prop-types';
import React from 'react';
import Modal from 'Components/Modal/Modal';
import SendWorksModalContent from './SendWorksModalContent';

function SendWorksModal({ target, isOpen, workIds, onModalClose }) {
  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onModalClose}
    >
      <SendWorksModalContent
        target={target}
        workIds={workIds}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

SendWorksModal.propTypes = {
  target: PropTypes.string.isRequired,
  isOpen: PropTypes.bool.isRequired,
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default SendWorksModal;
