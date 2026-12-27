import PropTypes from 'prop-types';
import React, { useCallback, useState } from 'react';
import Link from 'Components/Link/Link';
import translate from 'Utilities/String/translate';
import { collapsedAuthorCount, workAuthorUrl } from 'Work/workAuthors';
import styles from './WorkDetailsAuthors.css';

// Every researcher in the paper's order, the first few until "Show all" is pressed (#88)
function WorkDetailsAuthors({ authors, isTruncated }) {
  const [isExpanded, setIsExpanded] = useState(false);
  const onTogglePress = useCallback(() => setIsExpanded((value) => !value), []);

  const isLong = authors.length > collapsedAuthorCount;
  const shown = isExpanded ? authors : authors.slice(0, collapsedAuthorCount);

  return (
    <div className={styles.authors}>
      {
        shown.map((researcher, index) => {
          const url = workAuthorUrl(researcher);

          return (
            <span key={researcher.position}>
              {index > 0 && ', '}

              {
                url ?
                  <Link
                    className={researcher.researcherId ? styles.researcher : styles.researcher}
                    to={url}
                    title={researcher.researcherId ? undefined : translate('FindAuthorTooltip', { name: researcher.name })}
                  >
                    {researcher.name}
                  </Link> :
                  researcher.name
              }
            </span>
          );
        })
      }

      {
        isTruncated && (isExpanded || !isLong) &&
          <span>{`, ${translate('AndMoreAuthors')}`}</span>
      }

      {
        isLong &&
          <Link
            className={styles.toggle}
            onPress={onTogglePress}
          >
            {isExpanded ? translate('ShowFewerAuthors') : translate('ShowAllAuthors', { count: authors.length })}
          </Link>
      }
    </div>
  );
}

WorkDetailsAuthors.propTypes = {
  authors: PropTypes.arrayOf(PropTypes.object).isRequired,
  isTruncated: PropTypes.bool
};

export default WorkDetailsAuthors;
