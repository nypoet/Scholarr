import PropTypes from 'prop-types';
import React from 'react';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './RetractedMarker.css';

// A red warning icon before the title of a retracted work in lists
function RetractedMarker({ isRetracted }) {
  if (!isRetracted) {
    return null;
  }

  return (
    <Icon
      className={styles.marker}
      name={icons.WARNING}
      title={translate('Retracted')}
    />
  );
}

RetractedMarker.propTypes = {
  isRetracted: PropTypes.bool
};

export default RetractedMarker;
