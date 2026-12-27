import PropTypes from 'prop-types';
import React, { Component } from 'react';
import TextTruncate from 'react-text-truncate';
import CheckInput from 'Components/Form/CheckInput';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import { icons } from 'Helpers/Props';
import DeleteResearcherModal from 'Researcher/Delete/DeleteResearcherModal';
import EditResearcherModalConnector from 'Researcher/Edit/EditResearcherModalConnector';
import dimensions from 'Styles/Variables/dimensions';
import fonts from 'Styles/Variables/fonts';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import stripHtml from 'Utilities/String/stripHtml';
import translate from 'Utilities/String/translate';
import WorkIndexProgressBar from 'Work/Index/ProgressBar/WorkIndexProgressBar';
import PaperPicture from 'Work/PaperPicture';
import RetractedCorner from 'Work/RetractedCorner';
import WorkIndexOverviewInfo from './WorkIndexOverviewInfo';
import styles from './WorkIndexOverview.css';

const columnPadding = parseInt(dimensions.researcherIndexColumnPadding);
const columnPaddingSmallScreen = parseInt(dimensions.researcherIndexColumnPaddingSmallScreen);
const defaultFontSize = parseInt(fonts.defaultFontSize);
const lineHeight = parseFloat(fonts.lineHeight);

// Hardcoded height beased on line-height of 32 + bottom margin of 10.
// Less side-effecty than using react-measure.
export const titleRowHeight = 42;

// On a phone the details fill the space beside the card, so the abstract goes below it
const smallScreenLines = 3;
export const smallScreenAbstractHeight = Math.ceil(smallScreenLines * defaultFontSize * lineHeight) + 5;

function getContentHeight(rowHeight, isSmallScreen) {
  const padding = isSmallScreen ? columnPaddingSmallScreen : columnPadding;

  return rowHeight - padding - (isSmallScreen ? smallScreenAbstractHeight : 0);
}

class WorkIndexOverview extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: false,
      overview: null
    };
  }

  componentDidMount() {
    const { id } = this.props;

    // Note that this component is lazy loaded by the virtualised view.
    // We want to avoid storing overviews for *all* works which is
    // why it's not put into the redux store
    const promise = createAjaxRequest({
      url: `/work/${id}/overview`
    }).request;

    promise.done((data) => {
      this.setState({ overview: data.overview || '' });
    });
  }

  //
  // Listeners

  onEditResearcherPress = () => {
    this.setState({ isEditResearcherModalOpen: true });
  };

  onEditResearcherModalClose = () => {
    this.setState({ isEditResearcherModalOpen: false });
  };

  onDeleteResearcherPress = () => {
    this.setState({
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: true
    });
  };

  onDeleteResearcherModalClose = () => {
    this.setState({ isDeleteResearcherModalOpen: false });
  };

  onChange = ({ value, shiftKey }) => {
    const {
      id,
      onSelectedChange
    } = this.props;

    onSelectedChange({ id, value, shiftKey });
  };

  //
  // Render

  render() {
    const {
      id,
      title,
      monitored,
      titleSlug,
      nextAiring,
      statistics,
      posterWidth,
      posterHeight,
      qualityProfile,
      overviewOptions,
      showSearchAction,
      showRelativeDates,
      shortDateFormat,
      longDateFormat,
      timeFormat,
      rowHeight,
      isSmallScreen,
      isRefreshingWork,
      isSearchingWork,
      onRefreshWorkPress,
      onSearchPress,
      isEditorActive,
      isSelected,
      isRetracted,
      ...otherProps
    } = this.props;

    const {
      workCount,
      sizeOnDisk,
      workFileCount,
      totalWorkCount
    } = statistics;

    const {
      overview,
      isEditResearcherModalOpen,
      isDeleteResearcherModalOpen
    } = this.state;

    const link = `/work/${titleSlug}`;

    const elementStyle = {
      width: `${posterWidth}px`,
      height: `${posterHeight}px`
    };

    const contentHeight = getContentHeight(rowHeight, isSmallScreen);
    const overviewHeight = contentHeight - titleRowHeight;

    // null until it is loaded, so the message doesn't flash up for every paper
    const abstract = stripHtml(overview ?? '');
    const hasNoAbstract = overview !== null && !abstract;

    const abstractLink = (
      <Link
        className={isSmallScreen ? styles.overviewBelow : styles.overview}
        to={link}
      >
        {
          hasNoAbstract ?
            <span className={styles.noAbstract}>{translate('NoAbstractAvailable')}</span> :
            <TextTruncate
              line={isSmallScreen ? smallScreenLines : Math.floor(overviewHeight / (defaultFontSize * lineHeight))}
              text={abstract}
            />
        }
      </Link>
    );

    return (
      <div className={styles.container}>
        <div className={styles.content}>
          <div className={styles.posterContainer}>
            {
              isEditorActive &&
                <div className={styles.editorSelect}>
                  <CheckInput
                    className={styles.checkInput}
                    name={id.toString()}
                    value={isSelected}
                    onChange={this.onChange}
                  />
                </div>
            }
            {
              status === 'ended' &&
                <div
                  className={styles.ended}
                  title={translate('Ended')}
                />
            }

            <RetractedCorner isRetracted={isRetracted} />

            <Link
              className={styles.link}
              style={elementStyle}
              to={link}
            >
              <PaperPicture
                className={styles.poster}
                paper={this.props}
                width={posterWidth}
                height={posterHeight}
                blurBackground={true}
              />
            </Link>

            <WorkIndexProgressBar
              monitored={monitored}
              workCount={workCount}
              workFileCount={workFileCount}
              totalWorkCount={totalWorkCount}
              posterWidth={posterWidth}
              detailedProgressBar={overviewOptions.detailedProgressBar}
            />
          </div>

          <div className={styles.info} style={{ maxHeight: contentHeight }}>
            <div className={styles.titleRow}>
              <Link
                className={styles.title}
                to={link}
              >
                {title}
              </Link>

              <div className={styles.actions}>
                <SpinnerIconButton
                  name={icons.REFRESH}
                  title={translate('RefreshBook')}
                  isSpinning={isRefreshingWork}
                  onPress={onRefreshWorkPress}
                />

                {
                  showSearchAction &&
                    <SpinnerIconButton
                      className={styles.action}
                      name={icons.SEARCH}
                      title={translate('SearchForMonitoredBooks')}
                      isSpinning={isSearchingWork}
                      onPress={onSearchPress}
                    />
                }

                <IconButton
                  name={icons.EDIT}
                  title={translate('EditAuthor')}
                  onPress={this.onEditResearcherPress}
                />
              </div>
            </div>

            <div className={styles.details}>

              {!isSmallScreen && abstractLink}

              <WorkIndexOverviewInfo
                height={overviewHeight}
                monitored={monitored}
                sizeOnDisk={sizeOnDisk}
                qualityProfile={qualityProfile}
                showRelativeDates={showRelativeDates}
                shortDateFormat={shortDateFormat}
                longDateFormat={longDateFormat}
                timeFormat={timeFormat}
                {...overviewOptions}
                {...otherProps}
              />
            </div>
          </div>
        </div>

        {isSmallScreen && abstractLink}

        <EditResearcherModalConnector
          isOpen={isEditResearcherModalOpen}
          researcherId={id}
          onModalClose={this.onEditResearcherModalClose}
          onDeleteResearcherPress={this.onDeleteResearcherPress}
        />

        <DeleteResearcherModal
          isOpen={isDeleteResearcherModalOpen}
          researcherId={id}
          onModalClose={this.onDeleteResearcherModalClose}
        />
      </div>
    );
  }
}

WorkIndexOverview.propTypes = {
  id: PropTypes.number.isRequired,
  title: PropTypes.string.isRequired,
  monitored: PropTypes.bool.isRequired,
  titleSlug: PropTypes.string.isRequired,
  nextAiring: PropTypes.string,
  statistics: PropTypes.object.isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  posterWidth: PropTypes.number.isRequired,
  posterHeight: PropTypes.number.isRequired,
  rowHeight: PropTypes.number.isRequired,
  qualityProfile: PropTypes.object.isRequired,
  overviewOptions: PropTypes.object.isRequired,
  showSearchAction: PropTypes.bool.isRequired,
  showRelativeDates: PropTypes.bool.isRequired,
  shortDateFormat: PropTypes.string.isRequired,
  longDateFormat: PropTypes.string.isRequired,
  timeFormat: PropTypes.string.isRequired,
  isSmallScreen: PropTypes.bool.isRequired,
  isRefreshingWork: PropTypes.bool.isRequired,
  isSearchingWork: PropTypes.bool.isRequired,
  onRefreshWorkPress: PropTypes.func.isRequired,
  onSearchPress: PropTypes.func.isRequired,
  isEditorActive: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool,
  isRetracted: PropTypes.bool,
  onSelectedChange: PropTypes.func.isRequired
};

WorkIndexOverview.defaultProps = {
  statistics: {
    workCount: 0,
    workFileCount: 0,
    totalWorkCount: 0
  }
};

export default WorkIndexOverview;
