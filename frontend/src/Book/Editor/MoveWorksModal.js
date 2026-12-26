import PropTypes from 'prop-types';
import React from 'react';
import Button from 'Components/Link/Button';
import Modal from 'Components/Modal/Modal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds, sizes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

// Asks before many works and their files move to another researcher (#95)
function MoveWorksModal({ isOpen, name, moving, files, already, notAuthor, onMovePress, onModalClose }) {
  return (
    <Modal
      isOpen={isOpen}
      size={sizes.MEDIUM}
      onModalClose={onModalClose}
    >
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {translate('MoveWorks')}
        </ModalHeader>

        <ModalBody>
          <div>
            {translate(moving.length === 1 ? 'MoveWorksQuestionOne' : 'MoveWorksQuestionMany', { count: moving.length, files, name })}
          </div>

          {
            notAuthor > 0 &&
              <div>
                {translate(notAuthor === 1 ? 'MoveWorksNotAuthorOne' : 'MoveWorksNotAuthorMany', { count: notAuthor, name })}
              </div>
          }

          {
            already > 0 &&
              <div>
                {translate(already === 1 ? 'MoveWorksAlreadyOne' : 'MoveWorksAlreadyMany', { count: already, name })}
              </div>
          }
        </ModalBody>

        <ModalFooter>
          <Button onPress={onModalClose}>
            {translate('Cancel')}
          </Button>

          <Button
            kind={kinds.PRIMARY}
            onPress={onMovePress}
          >
            {translate('Move')}
          </Button>
        </ModalFooter>
      </ModalContent>
    </Modal>
  );
}

MoveWorksModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  name: PropTypes.string.isRequired,
  moving: PropTypes.arrayOf(PropTypes.number).isRequired,
  files: PropTypes.number.isRequired,
  already: PropTypes.number.isRequired,
  notAuthor: PropTypes.number.isRequired,
  onMovePress: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default MoveWorksModal;
