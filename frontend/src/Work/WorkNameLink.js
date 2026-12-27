import PropTypes from 'prop-types';
import React from 'react';
import Link from 'Components/Link/Link';

function WorkNameLink({ titleSlug, title }) {
  const link = `/work/${titleSlug}`;

  return (
    <Link to={link}>
      {title}
    </Link>
  );
}

WorkNameLink.propTypes = {
  titleSlug: PropTypes.string.isRequired,
  title: PropTypes.string.isRequired
};

export default WorkNameLink;
