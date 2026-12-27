import PropTypes from 'prop-types';
import React from 'react';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { scrollDirections } from 'Helpers/Props';
import InteractiveSearchConnector from 'InteractiveSearch/InteractiveSearchConnector';
import translate from 'Utilities/String/translate';

function WorkInteractiveSearchModalContent(props) {
  const {
    workId,
    workTitle,
    researcherName,
    onModalClose
  } = props;

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {workId === null ?
          translate('InteractiveSearchModalHeader') :
          translate('InteractiveSearchModalHeaderBookAuthor', { workTitle, researcherName })
        }
      </ModalHeader>

      <ModalBody scrollDirection={scrollDirections.BOTH}>
        <InteractiveSearchConnector
          type="work"
          searchPayload={{
            workId
          }}
        />
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>
          {translate('Close')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

WorkInteractiveSearchModalContent.propTypes = {
  workId: PropTypes.number.isRequired,
  workTitle: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default WorkInteractiveSearchModalContent;
