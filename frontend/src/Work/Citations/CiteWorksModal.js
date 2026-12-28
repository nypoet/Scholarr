import PropTypes from 'prop-types';
import React from 'react';
import Modal from 'Components/Modal/Modal';
import CiteWorksModalContent from './CiteWorksModalContent';

function CiteWorksModal({ isOpen, workIds, onModalClose }) {
  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onModalClose}
    >
      <CiteWorksModalContent
        workIds={workIds}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

CiteWorksModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default CiteWorksModal;
