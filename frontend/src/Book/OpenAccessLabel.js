import classNames from 'classnames';
import PropTypes from 'prop-types';
import React from 'react';
import Label from 'Components/Label';
import { sizes } from 'Helpers/Props';
import { openAccess } from './paperFields';
import styles from './OpenAccessLabel.css';

function OpenAccessLabel({ className, status, size }) {
  const access = openAccess(status);

  if (!access) {
    return null;
  }

  return (
    <Label
      className={classNames(className, styles.label, styles[access.status])}
      size={size}
    >
      {access.label}
    </Label>
  );
}

OpenAccessLabel.propTypes = {
  className: PropTypes.string,
  status: PropTypes.string,
  size: PropTypes.oneOf(sizes.all)
};

OpenAccessLabel.defaultProps = {
  size: sizes.SMALL
};

export default OpenAccessLabel;
