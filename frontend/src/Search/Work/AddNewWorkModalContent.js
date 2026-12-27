import PropTypes from 'prop-types';
import React, { Component } from 'react';
import TextTruncate from 'react-text-truncate';
import CheckInput from 'Components/Form/CheckInput';
import SpinnerButton from 'Components/Link/SpinnerButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import stripHtml from 'Utilities/String/stripHtml';
import translate from 'Utilities/String/translate';
import PaperPicture from 'Work/PaperPicture';
import AddResearcherOptionsForm from '../Common/AddResearcherOptionsForm.js';
import styles from './AddNewWorkModalContent.css';

class AddNewWorkModalContent extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      searchForNewWork: false
    };
  }

  //
  // Listeners

  onSearchForNewWorkChange = ({ value }) => {
    this.setState({ searchForNewWork: value });
  };

  onAddWorkPress = () => {
    this.props.onAddWorkPress(this.state.searchForNewWork);
  };

  //
  // Render

  render() {
    const {
      workTitle,
      collectionTitle,
      researcherName,
      disambiguation,
      overview,
      paper,
      isAdding,
      isExistingResearcher,
      isSmallScreen,
      onModalClose,
      ...otherProps
    } = this.props;

    return (
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {translate('AddNewBook')}
        </ModalHeader>

        <ModalBody>
          <div className={styles.container}>
            {
              isSmallScreen ?
                null:
                <PaperPicture
                  className={styles.poster}
                  paper={paper}
                  width={160}
                  height={250}
                />
            }

            <div className={styles.info}>
              <div className={styles.name}>
                {workTitle}
              </div>

              {
                !!disambiguation &&
                  <span className={styles.disambiguation}>({disambiguation})</span>
              }

              {
                !!collectionTitle &&
                  <div className={styles.collection}>
                    {collectionTitle}
                  </div>
              }

              <div>
                <span className={styles.researcherName}> By: {researcherName}</span>
              </div>

              {
                overview ?
                  <div className={styles.overview}>
                    <TextTruncate
                      truncateText="…"
                      line={8}
                      text={stripHtml(overview)}
                    />
                  </div> :
                  null
              }

              {
                !isExistingResearcher &&
                  <AddResearcherOptionsForm
                    researcherName={researcherName}
                    includeNoneMetadataProfile={true}
                    includeSpecificWorkMonitor={true}
                    {...otherProps}
                  />
              }
            </div>
          </div>
        </ModalBody>

        <ModalFooter className={styles.modalFooter}>
          <label className={styles.searchForNewWorkLabelContainer}>
            <span className={styles.searchForNewWorkLabel}>
              {translate('StartSearchForNewBook')}
            </span>

            <CheckInput
              containerClassName={styles.searchForNewWorkContainer}
              className={styles.searchForNewWorkInput}
              name="searchForNewWork"
              value={this.state.searchForNewWork}
              onChange={this.onSearchForNewWorkChange}
            />
          </label>

          <SpinnerButton
            className={styles.addButton}
            kind={kinds.SUCCESS}
            isSpinning={isAdding}
            onPress={this.onAddWorkPress}
          >
            Add {workTitle}
          </SpinnerButton>
        </ModalFooter>
      </ModalContent>
    );
  }
}

AddNewWorkModalContent.propTypes = {
  workTitle: PropTypes.string.isRequired,
  collectionTitle: PropTypes.string,
  researcherName: PropTypes.string.isRequired,
  disambiguation: PropTypes.string,
  overview: PropTypes.string,
  paper: PropTypes.object.isRequired,
  isAdding: PropTypes.bool.isRequired,
  addError: PropTypes.object,
  isExistingResearcher: PropTypes.bool.isRequired,
  isSmallScreen: PropTypes.bool.isRequired,
  onModalClose: PropTypes.func.isRequired,
  onAddWorkPress: PropTypes.func.isRequired
};

export default AddNewWorkModalContent;
