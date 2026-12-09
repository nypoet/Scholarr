import classNames from 'classnames';
import PropTypes from 'prop-types';
import React from 'react';
import headerTitleSize from './headerTitleSize';
import styles from './HeaderTitle.css';

// A page header title: wraps to at most three lines, then ends in "…"; the full text shows on hover
function HeaderTitle({ text }) {
  return (
    <div
      className={classNames(styles.title, styles[headerTitleSize(text)])}
      title={text}
    >
      {text}
    </div>
  );
}

HeaderTitle.propTypes = {
  text: PropTypes.string.isRequired
};

export default HeaderTitle;
