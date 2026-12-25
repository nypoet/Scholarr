import PropTypes from 'prop-types';
import React, { useCallback, useState } from 'react';
import { collapsedAuthorCount, workAuthorUrl } from 'Book/workAuthors';
import Link from 'Components/Link/Link';
import translate from 'Utilities/String/translate';
import styles from './BookDetailsAuthors.css';

// Every author in the paper's order, the first few until "Show all" is pressed (#88)
function BookDetailsAuthors({ authors, isTruncated }) {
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
                    className={author.authorId ? styles.researcher : styles.author}
                    to={url}
                    title={author.authorId ? undefined : translate('FindAuthorTooltip', { name: author.name })}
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

BookDetailsAuthors.propTypes = {
  authors: PropTypes.arrayOf(PropTypes.object).isRequired,
  isTruncated: PropTypes.bool
};

export default BookDetailsAuthors;
