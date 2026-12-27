import PropTypes from 'prop-types';
import React from 'react';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './ResearcherIndexPosterInfo.css';

function ResearcherIndexPosterInfo(props) {
  const {
    qualityProfile,
    showQualityProfile,
    metadataProfile,
    added,
    nextWork,
    lastWork,
    workCount,
    path,
    sizeOnDisk,
    sortKey,
    showRelativeDates,
    shortDateFormat,
    timeFormat
  } = props;

  if (sortKey === 'qualityProfileId' && !showQualityProfile) {
    return (
      <div className={styles.info}>
        {qualityProfile.name}
      </div>
    );
  }

  if (sortKey === 'metadataProfileId') {
    return (
      <div className={styles.info}>
        {metadataProfile.name}
      </div>
    );
  }

  if (sortKey === 'added' && added) {
    const addedDate = getRelativeDate(
      added,
      shortDateFormat,
      showRelativeDates,
      {
        timeFormat,
        timeForToday: false
      }
    );

    return (
      <div className={styles.info}>
        {`Added ${addedDate}`}
      </div>
    );
  }

  if (sortKey === 'nextWork' && nextWork) {
    const date = getRelativeDate(
      nextWork.releaseDate,
      shortDateFormat,
      showRelativeDates,
      {
        timeFormat,
        timeForToday: false
      }
    );

    return (
      <div className={styles.info}>
        {translate('NextWorkDate', { date })}
      </div>
    );
  }

  if (sortKey === 'lastWork' && lastWork) {
    const date = getRelativeDate(
      lastWork.releaseDate,
      shortDateFormat,
      showRelativeDates,
      {
        timeFormat,
        timeForToday: false
      }
    );

    return (
      <div className={styles.info}>
        {translate('LastWorkDate', { date })}
      </div>
    );
  }

  if (sortKey === 'workCount') {
    let works = translate('WorkCountOne');

    if (workCount === 0) {
      works = translate('WorkCountNone');
    } else if (workCount > 1) {
      works = translate('WorkCountMany', { count: workCount });
    }

    return (
      <div className={styles.info}>
        {works}
      </div>
    );
  }

  if (sortKey === 'path') {
    return (
      <div className={styles.info}>
        {path}
      </div>
    );
  }

  if (sortKey === 'sizeOnDisk') {
    return (
      <div className={styles.info}>
        {formatBytes(sizeOnDisk)}
      </div>
    );
  }

  return null;
}

ResearcherIndexPosterInfo.propTypes = {
  qualityProfile: PropTypes.object.isRequired,
  showQualityProfile: PropTypes.bool.isRequired,
  metadataProfile: PropTypes.object.isRequired,
  added: PropTypes.string,
  nextWork: PropTypes.object,
  lastWork: PropTypes.object,
  workCount: PropTypes.number.isRequired,
  path: PropTypes.string.isRequired,
  sizeOnDisk: PropTypes.number,
  sortKey: PropTypes.string.isRequired,
  showRelativeDates: PropTypes.bool.isRequired,
  shortDateFormat: PropTypes.string.isRequired,
  timeFormat: PropTypes.string.isRequired
};

export default ResearcherIndexPosterInfo;
