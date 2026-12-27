import PropTypes from 'prop-types';
import React, { Component } from 'react';
import CheckInput from 'Components/Form/CheckInput';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import { icons } from 'Helpers/Props';
import DeleteResearcherModal from 'Researcher/Delete/DeleteResearcherModal';
import EditResearcherModalConnector from 'Researcher/Edit/EditResearcherModalConnector';
import ResearcherIndexProgressBar from 'Researcher/Index/ProgressBar/ResearcherIndexProgressBar';
import ResearcherPoster from 'Researcher/ResearcherPoster';
import researcherStats from 'Researcher/researcherStats';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import translate from 'Utilities/String/translate';
import ResearcherIndexPosterInfo from './ResearcherIndexPosterInfo';
import styles from './ResearcherIndexPoster.css';

class ResearcherIndexPoster extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      hasPosterError: false,
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: false
    };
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

  onPosterLoad = () => {
    if (this.state.hasPosterError) {
      this.setState({ hasPosterError: false });
    }
  };

  onPosterLoadError = () => {
    if (!this.state.hasPosterError) {
      this.setState({ hasPosterError: true });
    }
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
      researcherName,
      researcherNameLastFirst,
      monitored,
      titleSlug,
      status,
      nextAiring,
      statistics = {},
      images,
      posterWidth,
      posterHeight,
      detailedProgressBar,
      showTitle,
      showMonitored,
      showQualityProfile,
      statOptions,
      qualityProfile,
      metadataProfile,
      showSearchAction,
      showRelativeDates,
      shortDateFormat,
      timeFormat,
      isRefreshingResearcher,
      isSearchingResearcher,
      onRefreshResearcherPress,
      onSearchPress,
      isEditorActive,
      isSelected,
      onSelectedChange,
      ...otherProps
    } = this.props;

    const {
      workCount = 0,
      availableWorkCount = 0,
      workFileCount = 0,
      totalWorkCount = 0,
      sizeOnDisk = 0
    } = statistics;

    const {
      hasPosterError,
      isEditResearcherModalOpen,
      isDeleteResearcherModalOpen
    } = this.state;

    const link = `/researcher/${titleSlug}`;

    const elementStyle = {
      width: `${posterWidth}px`,
      height: `${posterHeight}px`,
      objectFit: 'contain'
    };

    return (
      <div>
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

            <Label className={styles.controls}>
              <SpinnerIconButton
                className={styles.action}
                name={icons.REFRESH}
                title={translate('RefreshAuthor')}
                isSpinning={isRefreshingResearcher}
                onPress={onRefreshResearcherPress}
              />

              {
                showSearchAction &&
                  <SpinnerIconButton
                    className={styles.action}
                    name={icons.SEARCH}
                    title={translate('SearchForMonitoredBooks')}
                    isSpinning={isSearchingResearcher}
                    onPress={onSearchPress}
                  />
              }

              <IconButton
                className={styles.action}
                name={icons.EDIT}
                title={translate('EditAuthor')}
                onPress={this.onEditResearcherPress}
              />
            </Label>

            {
              status === 'ended' &&
                <div
                  className={styles.ended}
                  title={translate('Ended')}
                />
            }

            <Link
              className={styles.link}
              style={elementStyle}
              to={link}
            >
              <ResearcherPoster
                className={styles.poster}
                style={elementStyle}
                images={images}
                size={250}
                lazy={false}
                overflow={true}
                blurBackground={true}
                onError={this.onPosterLoadError}
                onLoad={this.onPosterLoad}
              />

              {
                hasPosterError &&
                  <div className={styles.overlayTitle}>
                    {researcherName}
                  </div>
              }

            </Link>
          </div>

          <ResearcherIndexProgressBar
            monitored={monitored}
            status={status}
            workCount={workCount}
            availableWorkCount={availableWorkCount}
            workFileCount={workFileCount}
            totalWorkCount={totalWorkCount}
            posterWidth={posterWidth}
            detailedProgressBar={detailedProgressBar}
          />

          {
            showTitle !== 'no' &&
              <div className={styles.title}>
                {showTitle === 'firstLast' ? researcherName : researcherNameLastFirst}
              </div>
          }

          {
            showMonitored &&
              <div className={styles.title}>
                {monitored ? 'Monitored' : 'Unmonitored'}
              </div>
          }

          {showQualityProfile && !!qualityProfile?.name ? (
            <div className={styles.title} title={translate('QualityProfile')}>
              {qualityProfile.name}
            </div>
          ) : null}

          {
            researcherStats(this.props, statOptions).map((stat) => (
              <div
                key={stat.name}
                className={styles.title}
                title={stat.name === 'disambiguation' ? stat.text : stat.hint}
              >
                {stat.text}
              </div>
            ))
          }

          {
            nextAiring &&
              <div className={styles.nextAiring}>
                {
                  getRelativeDate(
                    nextAiring,
                    shortDateFormat,
                    showRelativeDates,
                    {
                      timeFormat,
                      timeForToday: true
                    }
                  )
                }
              </div>
          }
          <ResearcherIndexPosterInfo
            workCount={workCount}
            sizeOnDisk={sizeOnDisk}
            qualityProfile={qualityProfile}
            showQualityProfile={showQualityProfile}
            metadataProfile={metadataProfile}
            showRelativeDates={showRelativeDates}
            shortDateFormat={shortDateFormat}
            timeFormat={timeFormat}
            {...otherProps}
          />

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
      </div>
    );
  }
}

ResearcherIndexPoster.propTypes = {
  id: PropTypes.number.isRequired,
  researcherName: PropTypes.string.isRequired,
  researcherNameLastFirst: PropTypes.string.isRequired,
  monitored: PropTypes.bool.isRequired,
  status: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  nextAiring: PropTypes.string,
  statistics: PropTypes.object.isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  posterWidth: PropTypes.number.isRequired,
  posterHeight: PropTypes.number.isRequired,
  detailedProgressBar: PropTypes.bool.isRequired,
  showTitle: PropTypes.string.isRequired,
  showMonitored: PropTypes.bool.isRequired,
  showQualityProfile: PropTypes.bool.isRequired,
  statOptions: PropTypes.object.isRequired,
  qualityProfile: PropTypes.object.isRequired,
  metadataProfile: PropTypes.object.isRequired,
  showSearchAction: PropTypes.bool.isRequired,
  showRelativeDates: PropTypes.bool.isRequired,
  shortDateFormat: PropTypes.string.isRequired,
  timeFormat: PropTypes.string.isRequired,
  isRefreshingResearcher: PropTypes.bool.isRequired,
  isSearchingResearcher: PropTypes.bool.isRequired,
  onRefreshResearcherPress: PropTypes.func.isRequired,
  onSearchPress: PropTypes.func.isRequired,
  isEditorActive: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool,
  onSelectedChange: PropTypes.func.isRequired
};

ResearcherIndexPoster.defaultProps = {
  statistics: {
    workCount: 0,
    workFileCount: 0,
    totalWorkCount: 0
  }
};

export default ResearcherIndexPoster;
