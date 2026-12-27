import PropTypes from 'prop-types';
import React from 'react';
import PaperPicture from 'Work/PaperPicture';
import styles from './WorkSearchResult.css';

function WorkSearchResult(props) {
  const { name } = props;

  return (
    <div className={styles.result}>
      <PaperPicture
        className={styles.poster}
        paper={props}
        width={24}
        height={35}
      />

      <div className={styles.titles}>
        <div className={styles.title}>
          {name}
        </div>
      </div>
    </div>
  );
}

WorkSearchResult.propTypes = {
  name: PropTypes.string.isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  tags: PropTypes.arrayOf(PropTypes.object).isRequired,
  match: PropTypes.object.isRequired
};

export default WorkSearchResult;
