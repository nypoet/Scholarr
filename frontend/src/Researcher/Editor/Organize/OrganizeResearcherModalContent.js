import PropTypes from 'prop-types';
import React from 'react';
import Alert from 'Components/Alert';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './OrganizeResearcherModalContent.css';

function OrganizeResearcherModalContent(props) {
  const {
    researcherNames,
    onModalClose,
    onOrganizeResearcherPress
  } = props;

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('OrganizeSelectedResearchers')}
      </ModalHeader>

      <ModalBody>
        <Alert>
          {translate('OrganizeResearchersTip')}
          <Icon
            className={styles.renameIcon}
            name={icons.ORGANIZE}
          />
        </Alert>

        <div className={styles.message}>
          {translate('OrganizeSelectedResearchersMessage', { count: researcherNames.length })}
        </div>

        <ul>
          {
            researcherNames.map((researcherName) => {
              return (
                <li key={researcherName}>
                  {researcherName}
                </li>
              );
            })
          }
        </ul>
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>
          Cancel
        </Button>

        <Button
          kind={kinds.DANGER}
          onPress={onOrganizeResearcherPress}
        >
          Organize
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

OrganizeResearcherModalContent.propTypes = {
  researcherNames: PropTypes.arrayOf(PropTypes.string).isRequired,
  onModalClose: PropTypes.func.isRequired,
  onOrganizeResearcherPress: PropTypes.func.isRequired
};

export default OrganizeResearcherModalContent;
