import PropTypes from 'prop-types';
import React from 'react';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import styles from './WorkIndexOverviewInfoRow.css';

function WorkIndexOverviewInfoRow(props) {
  const {
    title,
    iconName,
    label,
    url
  } = props;

  return (
    <div
      className={styles.infoRow}
      title={title}
    >
      <Icon
        className={styles.icon}
        name={iconName}
        size={14}
      />

      {url ? <Link to={url}>{label}</Link> : label}
    </div>
  );
}

WorkIndexOverviewInfoRow.propTypes = {
  title: PropTypes.string,
  iconName: PropTypes.object.isRequired,
  label: PropTypes.string.isRequired,
  url: PropTypes.string
};

export default WorkIndexOverviewInfoRow;
