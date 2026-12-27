import PropTypes from 'prop-types';
import React from 'react';
import Button from 'Components/Link/Button';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './NoResearcher.css';

function NoResearcher(props) {
  const {
    totalItems,
    itemType
  } = props;

  if (totalItems > 0) {
    return (
      <div>
        <div className={styles.message}>
          {translate(itemType === 'works' ? 'AllWorksHiddenByFilter' : 'AllResearchersHiddenByFilter')}
        </div>
      </div>
    );
  }

  return (
    <div>
      <div className={styles.message}>
        {translate(itemType === 'works' ? 'NoWorksFoundHelpText' : 'NoResearchersFoundHelpText')}
      </div>

      <div className={styles.buttonContainer}>
        <Button
          to="/settings/mediamanagement"
          kind={kinds.PRIMARY}
        >
          {translate('AddRootFolder')}
        </Button>
      </div>

      <div className={styles.buttonContainer}>
        <Button
          to="/add/search"
          kind={kinds.PRIMARY}
        >
          {translate('AddNewAuthor')}
        </Button>
      </div>
    </div>
  );
}

NoResearcher.propTypes = {
  totalItems: PropTypes.number.isRequired,
  itemType: PropTypes.string.isRequired
};

NoResearcher.defaultProps = {
  itemType: 'researchers'
};

export default NoResearcher;
