import PropTypes from 'prop-types';
import React from 'react';
import Link from 'Components/Link/Link';

function WorkTitleLink({ titleSlug, title, disambiguation }) {
  const link = `/work/${titleSlug}`;

  return (
    <Link to={link}>
      {title}{disambiguation ? ` (${disambiguation})` : ''}
    </Link>
  );
}

WorkTitleLink.propTypes = {
  titleSlug: PropTypes.string.isRequired,
  title: PropTypes.string.isRequired,
  disambiguation: PropTypes.string
};

export default WorkTitleLink;
