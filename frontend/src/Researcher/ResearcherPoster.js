import PropTypes from 'prop-types';
import React from 'react';
import ResearcherImage from './ResearcherImage';

const posterPlaceholder = `${window.Scholarr.urlBase}/Content/Images/placeholder.svg`;

function ResearcherPoster(props) {
  return (
    <ResearcherImage
      {...props}
      placeholder={posterPlaceholder}
    />
  );
}

ResearcherPoster.propTypes = {
  size: PropTypes.number.isRequired
};

ResearcherPoster.defaultProps = {
  size: 250,
  coverType: 'poster'
};

export default ResearcherPoster;
