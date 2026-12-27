import PropTypes from 'prop-types';
import React from 'react';
import ProgressBar from 'Components/ProgressBar';
import { sizes } from 'Helpers/Props';
import getProgressBarKind from 'Utilities/Researcher/getProgressBarKind';
import translate from 'Utilities/String/translate';
import styles from './ResearcherIndexProgressBar.css';

function ResearcherIndexProgressBar(props) {
  const {
    monitored,
    status,
    workCount,
    availableWorkCount,
    workFileCount,
    totalWorkCount,
    posterWidth,
    detailedProgressBar
  } = props;

  const progress = workCount ? (availableWorkCount / workCount) * 100 : 100;
  const text = `${availableWorkCount} / ${workCount}`;

  return (
    <ProgressBar
      className={styles.progressBar}
      containerClassName={styles.progress}
      progress={progress}
      kind={getProgressBarKind(status, monitored, progress)}
      size={detailedProgressBar ? sizes.MEDIUM : sizes.SMALL}
      showText={detailedProgressBar}
      text={text}
      title={translate('AuthorProgressBarText', { workCount, availableWorkCount, workFileCount, totalWorkCount })}
      width={posterWidth}
    />
  );
}

ResearcherIndexProgressBar.propTypes = {
  monitored: PropTypes.bool.isRequired,
  status: PropTypes.string.isRequired,
  workCount: PropTypes.number.isRequired,
  availableWorkCount: PropTypes.number.isRequired,
  workFileCount: PropTypes.number.isRequired,
  totalWorkCount: PropTypes.number.isRequired,
  posterWidth: PropTypes.number.isRequired,
  detailedProgressBar: PropTypes.bool.isRequired
};

export default ResearcherIndexProgressBar;
