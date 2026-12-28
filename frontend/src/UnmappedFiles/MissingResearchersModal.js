import PropTypes from 'prop-types';
import React from 'react';
import Modal from 'Components/Modal/Modal';
import MissingResearchersModalContent from './MissingResearchersModalContent';

function MissingResearchersModal({ isOpen, onModalClose }) {
  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onModalClose}
    >
      {
        isOpen &&
          <MissingResearchersModalContent
            onModalClose={onModalClose}
          />
      }
    </Modal>
  );
}

MissingResearchersModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default MissingResearchersModal;
