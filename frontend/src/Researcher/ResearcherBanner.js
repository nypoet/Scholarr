import PropTypes from 'prop-types';
import React from 'react';
import ResearcherImage from './ResearcherImage';

const bannerPlaceholder = `${window.Scholarr.urlBase}/Content/Images/placeholder.svg`;

function ResearcherBanner(props) {
  return (
    <ResearcherImage
      {...props}
      coverType="banner"
      placeholder={bannerPlaceholder}
    />
  );
}

ResearcherBanner.propTypes = {
  size: PropTypes.number.isRequired
};

ResearcherBanner.defaultProps = {
  size: 70
};

export default ResearcherBanner;
