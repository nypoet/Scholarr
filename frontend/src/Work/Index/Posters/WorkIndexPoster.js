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
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import translate from 'Utilities/String/translate';
import cardFields from 'Work/cardFields';
import EditWorkModalConnector from 'Work/Edit/EditWorkModalConnector';
import WorkIndexProgressBar from 'Work/Index/ProgressBar/WorkIndexProgressBar';
import PaperPicture from 'Work/PaperPicture';
import RetractedCorner from 'Work/RetractedCorner';
import { allAuthors, shortAuthors } from 'Work/workAuthors';
import WorkIndexPosterInfo from './WorkIndexPosterInfo';
import styles from './WorkIndexPoster.css';

class WorkIndexPoster extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: false,
      isEditWorkModalOpen: false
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

  onEditWorkPress = () => {
    this.setState({ isEditWorkModalOpen: true });
  };

  onEditWorkModalClose = () => {
    this.setState({ isEditWorkModalOpen: false });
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
      researcherId,
      researcher,
      authors,
      authorsTruncated,
      monitored,
      titleSlug,
      nextAiring,
      statistics,
      posterWidth,
      posterHeight,
      detailedProgressBar,
      showTitle,
      showResearcher,
      showMonitored,
      showQualityProfile,
      fieldOptions,
      isRetracted,
      qualityProfile,
      showSearchAction,
      showRelativeDates,
      shortDateFormat,
      timeFormat,
      isRefreshingWork,
      isSearchingWork,
      onRefreshWorkPress,
      onSearchPress,
      isEditorActive,
      isSelected,
      onSelectedChange,
      ...otherProps
    } = this.props;

    const {
      workCount,
      sizeOnDisk,
      workFileCount,
      totalWorkCount
    } = statistics;

    const {
      isEditResearcherModalOpen,
      isDeleteResearcherModalOpen,
      isEditWorkModalOpen
    } = this.state;

    const link = `/work/${titleSlug}`;

    const elementStyle = {
      width: `${posterWidth}px`,
      height: `${posterHeight}px`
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
                className={styles.action}
                name={icons.INTERACTIVE}
                title={translate('EditAuthor')}
                onPress={this.onEditResearcherPress}
              />

              <IconButton
                className={styles.action}
                name={icons.EDIT}
                title={translate('EditBook')}
                onPress={this.onEditWorkPress}
              />
            </Label>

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
          </div>

          <WorkIndexProgressBar
            monitored={monitored}
            workCount={workCount}
            workFileCount={workFileCount}
            totalWorkCount={totalWorkCount}
            posterWidth={posterWidth}
            detailedProgressBar={detailedProgressBar}
          />

          {
            showTitle &&
              <div className={styles.title}>
                {title}
              </div>
          }

          {
            showResearcher &&
              <div
                className={styles.title}
                title={allAuthors(authors, authorsTruncated)}
              >
                {shortAuthors(authors, authorsTruncated) || researcher.researcherName}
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
            cardFields(this.props, fieldOptions).map((field) => (
              <div
                key={field.name}
                className={styles.title}
                title={field.title}
              >
                {field.url ? <Link to={field.url}>{field.text}</Link> : field.text}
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
          <WorkIndexPosterInfo
            researcher={researcher}
            workFileCount={workFileCount}
            sizeOnDisk={sizeOnDisk}
            qualityProfile={qualityProfile}
            showQualityProfile={showQualityProfile}
            showRelativeDates={showRelativeDates}
            shortDateFormat={shortDateFormat}
            timeFormat={timeFormat}
            {...otherProps}
          />

          <EditResearcherModalConnector
            isOpen={isEditResearcherModalOpen}
            researcherId={researcherId}
            onModalClose={this.onEditResearcherModalClose}
            onDeleteResearcherPress={this.onDeleteResearcherPress}
          />

          <DeleteResearcherModal
            isOpen={isDeleteResearcherModalOpen}
            researcherId={researcherId}
            onModalClose={this.onDeleteResearcherModalClose}
          />

          <EditWorkModalConnector
            isOpen={isEditWorkModalOpen}
            researcherId={researcherId}
            workId={id}
            onModalClose={this.onEditWorkModalClose}
          />
        </div>
      </div>
    );
  }
}

WorkIndexPoster.propTypes = {
  id: PropTypes.number.isRequired,
  title: PropTypes.string.isRequired,
  researcherId: PropTypes.number.isRequired,
  researcher: PropTypes.object.isRequired,
  authors: PropTypes.arrayOf(PropTypes.object),
  authorsTruncated: PropTypes.bool,
  monitored: PropTypes.bool.isRequired,
  titleSlug: PropTypes.string.isRequired,
  nextAiring: PropTypes.string,
  statistics: PropTypes.object.isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  posterWidth: PropTypes.number.isRequired,
  posterHeight: PropTypes.number.isRequired,
  detailedProgressBar: PropTypes.bool.isRequired,
  showTitle: PropTypes.bool.isRequired,
  showResearcher: PropTypes.bool.isRequired,
  showMonitored: PropTypes.bool.isRequired,
  showQualityProfile: PropTypes.bool.isRequired,
  fieldOptions: PropTypes.object.isRequired,
  isRetracted: PropTypes.bool,
  qualityProfile: PropTypes.object.isRequired,
  showSearchAction: PropTypes.bool.isRequired,
  showRelativeDates: PropTypes.bool.isRequired,
  shortDateFormat: PropTypes.string.isRequired,
  timeFormat: PropTypes.string.isRequired,
  isRefreshingWork: PropTypes.bool.isRequired,
  isSearchingWork: PropTypes.bool.isRequired,
  onRefreshWorkPress: PropTypes.func.isRequired,
  onSearchPress: PropTypes.func.isRequired,
  isEditorActive: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool,
  onSelectedChange: PropTypes.func.isRequired
};

WorkIndexPoster.defaultProps = {
  statistics: {
    workCount: 0,
    workFileCount: 0,
    totalWorkCount: 0
  }
};

export default WorkIndexPoster;
