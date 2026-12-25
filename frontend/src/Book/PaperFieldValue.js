import PropTypes from 'prop-types';
import React from 'react';
import Link from 'Components/Link/Link';
import OpenAccessLabel from './OpenAccessLabel';
import { doiUrl, workTypeName } from './paperFields';
import { allAuthors, shortAuthors } from './workAuthors';

// The content of a paper-field table cell; each table wraps it in its own cell component
function PaperFieldValue({ name, book }) {
  switch (name) {
    case 'authors':
      return (
        <span title={allAuthors(book.authors, book.authorsTruncated)}>
          {shortAuthors(book.authors, book.authorsTruncated)}
        </span>
      );
    case 'venueName':
      return book.venueName || '';
    case 'citationCount':
      return (book.citationCount ?? 0).toLocaleString();
    case 'workType':
      return workTypeName(book.workType) || '';
    case 'openAccessStatus':
      return <OpenAccessLabel status={book.openAccessStatus} />;
    case 'doi':
      return book.doi ? <Link to={doiUrl(book.doi)}>{book.doi}</Link> : '';
    default:
      return null;
  }
}

PaperFieldValue.propTypes = {
  name: PropTypes.string.isRequired,
  book: PropTypes.object.isRequired
};

export default PaperFieldValue;
