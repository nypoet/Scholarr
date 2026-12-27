import moment from 'moment';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import TextTruncate from 'react-text-truncate';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import { icons, sizes } from 'Helpers/Props';
import dimensions from 'Styles/Variables/dimensions';
import fonts from 'Styles/Variables/fonts';
import stripHtml from 'Utilities/String/stripHtml';
import translate from 'Utilities/String/translate';
import PaperPicture from 'Work/PaperPicture';
import AddNewWorkModal from './AddNewWorkModal';
import styles from './AddNewWorkSearchResult.css';

const columnPadding = parseInt(dimensions.researcherIndexColumnPadding);
const columnPaddingSmallScreen = parseInt(dimensions.researcherIndexColumnPaddingSmallScreen);
const defaultFontSize = parseInt(fonts.defaultFontSize);
const lineHeight = parseFloat(fonts.lineHeight);

function calculateHeight(rowHeight, isSmallScreen) {
  let height = rowHeight - 70;

  if (isSmallScreen) {
    height -= columnPaddingSmallScreen;
  } else {
    height -= columnPadding;
  }

  return height;
}

class AddNewWorkSearchResult extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isNewAddWorkModalOpen: false
    };
  }

  componentDidUpdate(prevProps) {
    if (!prevProps.isExistingWork && this.props.isExistingWork) {
      this.onAddWorkModalClose();
    }
  }

  //
  // Listeners

  onPress = () => {
    this.setState({ isNewAddWorkModalOpen: true });
  };

  onAddWorkModalClose = () => {
    this.setState({ isNewAddWorkModalOpen: false });
  };

  onMBLinkPress = (event) => {
    event.stopPropagation();
  };

  //
  // Render

  render() {
    const {
      foreignWorkId,
      titleSlug,
      title,
      collectionTitle,
      releaseDate,
      disambiguation,
      overview,
      researcher,
      isExistingWork,
      isExistingResearcher,
      isSmallScreen
    } = this.props;

    const {
      isNewAddWorkModalOpen
    } = this.state;

    const linkProps = isExistingWork ? { to: `/work/${titleSlug}` } : { onPress: this.onPress };

    const height = calculateHeight(230, isSmallScreen);

    return (
      <div className={styles.searchResult}>
        <Link
          className={styles.underlay}
          {...linkProps}
        />

        <div className={styles.overlay}>
          {
            !isSmallScreen &&
              <PaperPicture
                className={styles.poster}
                paper={this.props}
                width={160}
                height={250}
              />
          }

          <div className={styles.content}>
            <div className={styles.titleRow}>
              <div className={styles.titleContainer}>
                <div className={styles.title}>
                  {title}

                  {
                    !!disambiguation &&
                      <span className={styles.year}>({disambiguation})</span>
                  }
                </div>
              </div>

              <div className={styles.icons}>
                {
                  isExistingWork ?
                    <Icon
                      className={styles.alreadyExistsIcon}
                      name={icons.CHECK_CIRCLE}
                      size={36}
                      title={translate('AlreadyInYourLibrary')}
                    /> :
                    null
                }

                <Link
                  className={styles.mbLink}
                  to={`https://openalex.org/works/${foreignBookId}`}
                  title={translate('ViewOnOpenAlex')}
                  onPress={this.onMBLinkPress}
                >
                  <Icon
                    className={styles.mbLinkIcon}
                    name={icons.EXTERNAL_LINK}
                    size={28}
                  />
                </Link>
              </div>
            </div>

            {
              collectionTitle &&
                <div className={styles.collection}>
                  {collectionTitle}
                </div>
            }

            <div>
              {
                !!releaseDate &&
                  <Label size={sizes.LARGE}>
                    {moment(releaseDate).format('YYYY')}
                  </Label>
              }

            </div>

            <div
              className={styles.overview}
              style={{
                maxHeight: `${height}px`
              }}
            >
              <TextTruncate
                truncateText="…"
                line={Math.floor(height / (defaultFontSize * lineHeight))}
                text={stripHtml(overview)}
              />
            </div>
          </div>
        </div>

        <AddNewWorkModal
          isOpen={isNewAddWorkModalOpen && !isExistingWork}
          isExistingResearcher={isExistingResearcher}
          foreignWorkId={foreignWorkId}
          workTitle={title}
          collectionTitle={collectionTitle}
          disambiguation={disambiguation}
          researcherName={researcher.researcherName}
          overview={overview}
          folder={researcher.folder}
          paper={this.props}
          onModalClose={this.onAddWorkModalClose}
        />
      </div>
    );
  }
}

AddNewWorkSearchResult.propTypes = {
  foreignWorkId: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  title: PropTypes.string.isRequired,
  collectionTitle: PropTypes.string,
  releaseDate: PropTypes.string,
  disambiguation: PropTypes.string,
  overview: PropTypes.string,
  researcher: PropTypes.object,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  isExistingWork: PropTypes.bool.isRequired,
  isExistingResearcher: PropTypes.bool.isRequired,
  isSmallScreen: PropTypes.bool.isRequired
};

export default AddNewWorkSearchResult;
