import classNames from 'classnames';
import PropTypes from 'prop-types';
import React from 'react';
import Label from 'Components/Label';
import { sizes } from 'Helpers/Props';
import { openAccess } from './paperFields';
import styles from './OpenAccessLabel.css';

function OpenAccessLabel({ className, textClassName, status, size }) {
  const access = openAccess(status);

  if (!access) {
    return null;
  }

  return (
    <Label
      className={classNames(className, styles.label, styles[access.status])}
      size={size}
    >
      <span className={textClassName}>
        {access.label}
      </span>
    </Label>
  );
}

OpenAccessLabel.propTypes = {
  className: PropTypes.string,
  textClassName: PropTypes.string,
  status: PropTypes.string,
  size: PropTypes.oneOf(sizes.all)
};

OpenAccessLabel.defaultProps = {
  size: sizes.SMALL
};

export default OpenAccessLabel;
