import PropTypes from 'prop-types';
import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import WorkInteractiveSearchModalContent from './WorkInteractiveSearchModalContent';

function WorkInteractiveSearchModal(props) {
  const {
    isOpen,
    workId,
    workTitle,
    researcherName,
    onModalClose
  } = props;

  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      closeOnBackgroundClick={false}
      onModalClose={onModalClose}
    >
      <WorkInteractiveSearchModalContent
        workId={workId}
        workTitle={workTitle}
        researcherName={researcherName}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

WorkInteractiveSearchModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  workId: PropTypes.number.isRequired,
  workTitle: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default WorkInteractiveSearchModal;
