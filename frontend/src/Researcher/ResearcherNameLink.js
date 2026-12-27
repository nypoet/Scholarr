import PropTypes from 'prop-types';
import React from 'react';
import Link from 'Components/Link/Link';

function ResearcherNameLink({ titleSlug, researcherName, ...otherProps }) {
  const link = `/researcher/${titleSlug}`;

  return (
    <Link to={link} {...otherProps}>
      {researcherName}
    </Link>
  );
}

ResearcherNameLink.propTypes = {
  titleSlug: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired
};

export default ResearcherNameLink;
