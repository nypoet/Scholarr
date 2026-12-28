import PropTypes from 'prop-types';
import React, { useCallback, useState } from 'react';
import CheckInput from 'Components/Form/CheckInput';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './MissingResearcherRow.css';

function MissingResearcherRow(props) {
  const {
    foreignResearcherId,
    name,
    inLibrary,
    titles,
    paperCount,
    isSelected,
    onSelectedChange
  } = props;

  const [isExpanded, setIsExpanded] = useState(false);
  const onExpandPress = useCallback(() => setIsExpanded((value) => !value), []);

  return (
    <div className={styles.row}>
      <CheckInput
        containerClassName={styles.selectedContainer}
        name={foreignResearcherId}
        value={isSelected}
        onChange={onSelectedChange}
      />

      <div className={styles.details}>
        <Link
          className={styles.name}
          aria-expanded={isExpanded}
          onPress={onExpandPress}
        >
          <Icon
            className={styles.icon}
            name={isExpanded ? icons.COLLAPSE : icons.EXPAND}
          />
          {name}
        </Link>

        <span className={styles.count}>
          {paperCount}
          {inLibrary ? ` · ${translate('AlreadyInYourLibrary')}` : null}
        </span>

        {
          isExpanded &&
            <ul className={styles.titles}>
              {titles.map((title, index) => <li key={index}>{title}</li>)}
            </ul>
        }
      </div>
    </div>
  );
}

MissingResearcherRow.propTypes = {
  foreignResearcherId: PropTypes.string.isRequired,
  name: PropTypes.string.isRequired,
  inLibrary: PropTypes.bool.isRequired,
  titles: PropTypes.arrayOf(PropTypes.string).isRequired,
  paperCount: PropTypes.string.isRequired,
  isSelected: PropTypes.bool.isRequired,
  onSelectedChange: PropTypes.func.isRequired
};

export default MissingResearcherRow;
