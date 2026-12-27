import PropTypes from 'prop-types';
import React from 'react';
import AuthorImage from './AuthorImage';

const posterPlaceholder = `${window.Scholarr.urlBase}/Content/Images/placeholder.svg`;

function AuthorPoster(props) {
  return (
    <AuthorImage
      {...props}
      placeholder={posterPlaceholder}
    />
  );
}

AuthorPoster.propTypes = {
  size: PropTypes.number.isRequired
};

AuthorPoster.defaultProps = {
  size: 250,
  coverType: 'poster'
};

export default AuthorPoster;
