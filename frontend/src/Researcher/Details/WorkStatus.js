import PropTypes from 'prop-types';
import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import WorkQuality from 'Work/WorkQuality';
import styles from './WorkStatus.css';

function WorkStatus(props) {
  const {
    isAvailable,
    monitored,
    workFile
  } = props;

  const hasWorkFile = !!workFile;

  if (hasWorkFile) {
    const quality = workFile.quality;

    return (
      <div className={styles.center}>
        <WorkQuality
          title={quality.quality.name}
          size={workFile.size}
          quality={quality}
          isMonitored={monitored}
          isCutoffNotMet={workFile.qualityCutoffNotMet}
        />
      </div>
    );
  }

  if (!monitored) {
    return (
      <div className={styles.center}>
        <Label
          title={translate('NotMonitored')}
          kind={kinds.WARNING}
        >
          {translate('NotMonitored')}
        </Label>
      </div>
    );
  }

  if (isAvailable) {
    return (
      <div className={styles.center}>
        <Label
          title={translate('BookAvailableButMissing')}
          kind={kinds.DANGER}
        >
          {translate('Missing')}
        </Label>
      </div>
    );
  }

  return (
    <div className={styles.center}>
      <Label
        title={translate('NotAvailable')}
        kind={kinds.INFO}
      >
        {translate('NotAvailable')}
      </Label>
    </div>
  );
}

WorkStatus.propTypes = {
  isAvailable: PropTypes.bool,
  monitored: PropTypes.bool.isRequired,
  workFile: PropTypes.object
};

export default WorkStatus;
