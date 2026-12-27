import PropTypes from 'prop-types';
import React from 'react';
import AuthorImage from 'Author/AuthorImage';

const coverPlaceholder = `${window.Scholarr.urlBase}/Content/Images/placeholder.svg`;

function BookCover(props) {
  return (
    <AuthorImage
      {...props}
      coverType="cover"
      placeholder={coverPlaceholder}
    />
  );
}

BookCover.propTypes = {
  size: PropTypes.number.isRequired
};

BookCover.defaultProps = {
  size: 250
};

export default BookCover;
