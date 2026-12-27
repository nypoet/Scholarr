import PropTypes from 'prop-types';
import React, { Component } from 'react';
import TextTruncate from 'react-text-truncate';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import { icons, kinds, sizes } from 'Helpers/Props';
import ResearcherPoster from 'Researcher/ResearcherPoster';
import researcherStats from 'Researcher/researcherStats';
import dimensions from 'Styles/Variables/dimensions';
import fonts from 'Styles/Variables/fonts';
import stripHtml from 'Utilities/String/stripHtml';
import translate from 'Utilities/String/translate';
import AddNewResearcherModal from './AddNewResearcherModal';
import styles from './AddNewResearcherSearchResult.css';

const columnPadding = parseInt(dimensions.researcherIndexColumnPadding);
const columnPaddingSmallScreen = parseInt(dimensions.researcherIndexColumnPaddingSmallScreen);
const defaultFontSize = parseInt(fonts.defaultFontSize);
const lineHeight = parseFloat(fonts.lineHeight);

function calculateHeight(rowHeight, isSmallScreen) {
  let height = rowHeight - 45;

  if (isSmallScreen) {
    height -= columnPaddingSmallScreen;
  } else {
    height -= columnPadding;
  }

  return height;
}

class AddNewResearcherSearchResult extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isNewAddResearcherModalOpen: false
    };
  }

  componentDidUpdate(prevProps) {
    if (!prevProps.isExistingResearcher && this.props.isExistingResearcher) {
      this.onAddResearcherModalClose();
    }
  }

  //
  // Listeners

  onPress = () => {
    this.setState({ isNewAddResearcherModalOpen: true });
  };

  onAddResearcherModalClose = () => {
    this.setState({ isNewAddResearcherModalOpen: false });
  };

  onMBLinkPress = (event) => {
    event.stopPropagation();
  };

  //
  // Render

  render() {
    const {
      foreignResearcherId,
      titleSlug,
      researcherName,
      year,
      disambiguation,
      status,
      overview,
      folder,
      images,
      isExistingResearcher,
      isSmallScreen,
      uiSettings
    } = this.props;

    const {
      isNewAddResearcherModalOpen
    } = this.state;

    const linkProps = isExistingResearcher ? { to: `/researcher/${titleSlug}` } : { onPress: this.onPress };

    const endedString = 'Deceased';

    // The institution is always next to the name: it tells people with the same name apart
    const stats = researcherStats(this.props, { ...uiSettings, showResearcherInstitution: false });

    const height = calculateHeight(230, isSmallScreen);

    return (
      <div className={styles.searchResult}>
        <Link
          className={styles.underlay}
          {...linkProps}
        />

        <div className={styles.overlay}>
          {
            isSmallScreen ?
              null :
              <ResearcherPoster
                className={styles.poster}
                images={images}
                size={250}
                overflow={true}
                lazy={false}
              />
          }

          <div className={styles.content}>
            <div className={styles.nameRow}>
              <div className={styles.nameContainer}>
                <div className={styles.name}>
                  {researcherName}

                  {
                    !researcherName.contains(year) && year ?
                      <span className={styles.year}>
                        ({year})
                      </span> :
                      null
                  }
                  {
                    !!disambiguation &&
                      <span className={styles.year}>({disambiguation})</span>
                  }
                </div>
              </div>

              <div className={styles.icons}>
                {
                  isExistingResearcher ?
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
                  to={`https://openalex.org/authors/${foreignResearcherId}`}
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

            <div>
              {
                status === 'ended' ?
                  <Label
                    kind={kinds.DANGER}
                    size={sizes.LARGE}
                  >
                    {endedString}
                  </Label> :
                  null
              }
              {
                stats.map((stat) => (
                  <Label
                    key={stat.name}
                    title={stat.hint}
                    size={sizes.LARGE}
                  >
                    {stat.text}
                  </Label>
                ))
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

        <AddNewResearcherModal
          isOpen={isNewAddResearcherModalOpen && !isExistingResearcher}
          foreignResearcherId={foreignResearcherId}
          researcherName={researcherName}
          disambiguation={disambiguation}
          year={year}
          overview={overview}
          folder={folder}
          images={images}
          onModalClose={this.onAddResearcherModalClose}
        />
      </div>
    );
  }
}

AddNewResearcherSearchResult.propTypes = {
  foreignResearcherId: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired,
  year: PropTypes.number,
  disambiguation: PropTypes.string,
  status: PropTypes.string.isRequired,
  overview: PropTypes.string,
  folder: PropTypes.string.isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  isExistingResearcher: PropTypes.bool.isRequired,
  isSmallScreen: PropTypes.bool.isRequired,
  uiSettings: PropTypes.object.isRequired
};

export default AddNewResearcherSearchResult;
