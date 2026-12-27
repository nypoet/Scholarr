import PropTypes from 'prop-types';
import React from 'react';
import ProgressBar from 'Components/ProgressBar';
import { sizes } from 'Helpers/Props';
import getProgressBarKind from 'Utilities/Researcher/getProgressBarKind';
import translate from 'Utilities/String/translate';
import styles from './WorkIndexProgressBar.css';

function WorkIndexProgressBar(props) {
  const {
    monitored,
    workCount,
    workFileCount,
    totalWorkCount,
    posterWidth,
    detailedProgressBar
  } = props;

  const progress = workFileCount && workCount ? (totalWorkCount / workCount) * 100 : 0;
  const text = `${workFileCount ? workCount : 0} / ${totalWorkCount}`;

  return (
    <ProgressBar
      className={styles.progressBar}
      containerClassName={styles.progress}
      progress={100}
      kind={getProgressBarKind('ended', monitored, progress)}
      size={detailedProgressBar ? sizes.MEDIUM : sizes.SMALL}
      showText={detailedProgressBar}
      text={text}
      title={translate('BookProgressBarText', {
        workCount: workFileCount ? workCount : 0,
        workFileCount,
        totalWorkCount
      })}
      width={posterWidth}
    />
  );
}

WorkIndexProgressBar.propTypes = {
  monitored: PropTypes.bool.isRequired,
  workCount: PropTypes.number.isRequired,
  workFileCount: PropTypes.number.isRequired,
  totalWorkCount: PropTypes.number.isRequired,
  posterWidth: PropTypes.number.isRequired,
  detailedProgressBar: PropTypes.bool.isRequired
};

export default WorkIndexProgressBar;
