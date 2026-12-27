import PropTypes from 'prop-types';
import React from 'react';
import Link from 'Components/Link/Link';
import OpenAccessLabel from './OpenAccessLabel';
import { doiUrl, workTypeName } from './paperFields';
import { allAuthors, shortAuthors } from './workAuthors';

// The content of a paper-field table cell; each table wraps it in its own cell component
function PaperFieldValue({ name, work }) {
  switch (name) {
    case 'authors':
      return (
        <span title={allAuthors(work.authors, work.authorsTruncated)}>
          {shortAuthors(work.authors, work.authorsTruncated)}
        </span>
      );
    case 'venueName':
      return work.venueName || '';
    case 'citationCount':
      return (work.citationCount ?? 0).toLocaleString();
    case 'workType':
      return workTypeName(work.workType) || '';
    case 'openAccessStatus':
      return <OpenAccessLabel status={work.openAccessStatus} />;
    case 'doi':
      return work.doi ? <Link to={doiUrl(work.doi)}>{work.doi}</Link> : '';
    default:
      return null;
  }
}

PaperFieldValue.propTypes = {
  name: PropTypes.string.isRequired,
  work: PropTypes.object.isRequired
};

export default PaperFieldValue;
