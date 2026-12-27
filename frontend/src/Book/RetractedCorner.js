import PropTypes from 'prop-types';
import React from 'react';
import Label from 'Components/Label';
import { kinds, sizes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './RetractedCorner.css';

// Marks a retracted paper on its poster. There is no switch: it should never be missed (#51)
function RetractedCorner({ isRetracted }) {
  return isRetracted ?
    <Label
      className={styles.retracted}
      kind={kinds.DANGER}
      size={sizes.MEDIUM}
    >
      {translate('Retracted')}
    </Label> :
    null;
}

RetractedCorner.propTypes = {
  isRetracted: PropTypes.bool
};

export default RetractedCorner;
