import PropTypes from 'prop-types';
import React, { Component } from 'react';
import FormGroup from 'Components/Form/FormGroup';
import FormInputGroup from 'Components/Form/FormInputGroup';
import FormLabel from 'Components/Form/FormLabel';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { inputTypes, kinds } from 'Helpers/Props';
import HandoverNote from 'Researcher/Delete/HandoverNote';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './DeleteResearcherModalContent.css';

class DeleteResearcherModalContent extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      deleteFiles: false
    };
  }

  //
  // Listeners

  onDeleteFilesChange = ({ value }) => {
    this.setState({ deleteFiles: value });
  };

  onDeleteResearcherConfirmed = () => {
    const deleteFiles = this.state.deleteFiles;

    this.setState({ deleteFiles: false });
    this.props.onDeleteSelectedPress(deleteFiles);
  };

  //
  // Render

  render() {
    const {
      researcher,
      handovers,
      workFileCount,
      sizeOnDisk,
      onModalClose
    } = this.props;
    const deleteFiles = this.state.deleteFiles;

    return (
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {translate('DeleteSelectedResearchers')}
        </ModalHeader>

        <ModalBody>
          <div>
            <FormGroup>
              <FormLabel>{translate(researcher.length > 1 ? 'DeleteResearcherFolders' : 'DeleteResearcherFolder')}</FormLabel>

              <FormInputGroup
                type={inputTypes.CHECK}
                name="deleteFiles"
                value={deleteFiles}
                helpText={translate(researcher.length > 1 ? 'DeleteResearcherFoldersHelpText' : 'DeleteResearcherFolderHelpText')}
                kind={kinds.DANGER}
                onChange={this.onDeleteFilesChange}
              />
            </FormGroup>
          </div>

          <div className={styles.message}>
            {translate(deleteFiles ? 'DeleteSelectedResearchersAndContentsMessage' : 'DeleteSelectedResearchersMessage', { count: researcher.length })}
          </div>

          <ul>
            {
              researcher.map((s) => {
                return (
                  <li key={s.researcherName}>
                    <span>{s.researcherName}</span>

                    {
                      deleteFiles &&
                        <span className={styles.pathContainer}>
                          -
                          <span className={styles.path}>
                            {s.path}
                          </span>
                        </span>
                    }
                  </li>
                );
              })
            }
          </ul>

          <HandoverNote
            handovers={handovers}
            deleteFiles={deleteFiles}
          />

          {
            deleteFiles && !!workFileCount &&
              <div className={styles.deleteFilesMessage}>
                {translate(workFileCount === 1 ? 'WorkFilesTotalingOne' : 'WorkFilesTotalingMany', { count: workFileCount, size: formatBytes(sizeOnDisk) })}
              </div>
          }
        </ModalBody>

        <ModalFooter>
          <Button onPress={onModalClose}>
            Cancel
          </Button>

          <Button
            kind={kinds.DANGER}
            onPress={this.onDeleteResearcherConfirmed}
          >
            Delete
          </Button>
        </ModalFooter>
      </ModalContent>
    );
  }
}

DeleteResearcherModalContent.propTypes = {
  researcher: PropTypes.arrayOf(PropTypes.object).isRequired,
  handovers: PropTypes.arrayOf(PropTypes.object).isRequired,
  workFileCount: PropTypes.number.isRequired,
  sizeOnDisk: PropTypes.number.isRequired,
  onModalClose: PropTypes.func.isRequired,
  onDeleteSelectedPress: PropTypes.func.isRequired
};

export default DeleteResearcherModalContent;
