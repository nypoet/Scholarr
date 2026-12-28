import PropTypes from 'prop-types';
import React from 'react';
import Modal from 'Components/Modal/Modal';
import PdfDetailsModalContent from './PdfDetailsModalContent';

function PdfDetailsModal({ isOpen, workIds, onModalClose }) {
  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onModalClose}
    >
      <PdfDetailsModalContent
        workIds={workIds}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

PdfDetailsModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default PdfDetailsModal;
