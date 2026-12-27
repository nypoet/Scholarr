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
import ResearcherPoster from 'Researcher/ResearcherPoster';
import translate from 'Utilities/String/translate';
import AddResearcherOptionsForm from '../Common/AddResearcherOptionsForm.js';
import styles from './AddNewResearcherModalContent.css';

class AddNewResearcherModalContent extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      searchForMissingWorks: false
    };
  }

  //
  // Listeners

  onSearchForMissingWorksChange = ({ value }) => {
    this.setState({ searchForMissingWorks: value });
  };

  onAddResearcherPress = () => {
    this.props.onAddResearcherPress(this.state.searchForMissingWorks);
  };

  //
  // Render

  render() {
    const {
      researcherName,
      disambiguation,
      overview,
      images,
      isAdding,
      isSmallScreen,
      onModalClose,
      ...otherProps
    } = this.props;

    return (
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {translate('AddNewAuthor')}
        </ModalHeader>

        <ModalBody>
          <div className={styles.container}>
            {
              isSmallScreen ?
                null:
                <div className={styles.poster}>
                  <ResearcherPoster
                    className={styles.poster}
                    images={images}
                    size={250}
                  />
                </div>
            }

            <div className={styles.info}>
              <div className={styles.name}>
                {researcherName}
              </div>

              {
                !!disambiguation &&
                  <span className={styles.disambiguation}>({disambiguation})</span>
              }

              {
                overview ?
                  <div className={styles.overview}>
                    <TextTruncate
                      truncateText="…"
                      line={8}
                      text={overview}
                    />
                  </div> :
                  null
              }

              <AddResearcherOptionsForm
                includeNoneMetadataProfile={false}
                {...otherProps}
              />

            </div>
          </div>
        </ModalBody>

        <ModalFooter className={styles.modalFooter}>
          <label className={styles.searchForMissingWorksLabelContainer}>
            <span className={styles.searchForMissingWorksLabel}>
              {translate('StartSearchForMissingBooks')}
            </span>

            <CheckInput
              containerClassName={styles.searchForMissingWorksContainer}
              className={styles.searchForMissingWorksInput}
              name="searchForMissingWorks"
              value={this.state.searchForMissingWorks}
              onChange={this.onSearchForMissingWorksChange}
            />
          </label>

          <SpinnerButton
            className={styles.addButton}
            kind={kinds.SUCCESS}
            isSpinning={isAdding}
            onPress={this.onAddResearcherPress}
          >
            Add {researcherName}
          </SpinnerButton>
        </ModalFooter>
      </ModalContent>
    );
  }
}

AddNewResearcherModalContent.propTypes = {
  researcherName: PropTypes.string.isRequired,
  disambiguation: PropTypes.string,
  overview: PropTypes.string,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  isAdding: PropTypes.bool.isRequired,
  addError: PropTypes.object,
  isSmallScreen: PropTypes.bool.isRequired,
  onModalClose: PropTypes.func.isRequired,
  onAddResearcherPress: PropTypes.func.isRequired
};

export default AddNewResearcherModalContent;
