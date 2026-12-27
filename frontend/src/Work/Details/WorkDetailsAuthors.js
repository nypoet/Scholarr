import PropTypes from 'prop-types';
import React, { useCallback, useState } from 'react';
import Link from 'Components/Link/Link';
import translate from 'Utilities/String/translate';
import { collapsedAuthorCount, workAuthorUrl } from 'Work/workAuthors';
import styles from './WorkDetailsAuthors.css';

// Every author in the paper's order, the first few until "Show all" is pressed (#88)
function WorkDetailsAuthors({ authors, isTruncated }) {
  const [isExpanded, setIsExpanded] = useState(false);
  const onTogglePress = useCallback(() => setIsExpanded((value) => !value), []);

  const isLong = authors.length > collapsedAuthorCount;
  const shown = isExpanded ? authors : authors.slice(0, collapsedAuthorCount);

  return (
    <div className={styles.authors}>
      {
        shown.map((author, index) => {
          const url = workAuthorUrl(author);

          return (
            <span key={author.position}>
              {index > 0 && ', '}

              {
                url ?
                  <Link
                    className={author.researcherId ? styles.researcher : styles.author}
                    to={url}
                    title={author.researcherId ? undefined : translate('FindAuthorTooltip', { name: author.name })}
                  >
                    {author.name}
                  </Link> :
                  author.name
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
