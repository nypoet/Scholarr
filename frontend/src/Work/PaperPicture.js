import PropTypes from 'prop-types';
import React, { useState } from 'react';
import ResearcherPoster from 'Researcher/ResearcherPoster';
import PaperCard from './PaperCard';

// A work's cover picture, or the card drawn for a paper without one (#120)
function PaperPicture({ className, paper, width, height, blurBackground }) {
  const [failedUrl, setFailedUrl] = useState(null);
  const url = paper.images?.find((image) => image.coverType === 'cover')?.url;

  if (!url || url === failedUrl) {
    return (
      <PaperCard
        className={className}
        paper={paper}
        width={width}
        height={height}
      />
    );
  }

  return (
    <ResearcherPoster
      className={className}
      style={{
        width: `${width}px`,
        height: `${height}px`,
        objectFit: 'contain'
      }}
      images={paper.images}
      coverType="cover"
      size={250}
      lazy={false}
      blurBackground={blurBackground}
      onError={() => setFailedUrl(url)}
    />
  );
}

PaperPicture.propTypes = {
  className: PropTypes.string,
  paper: PropTypes.object.isRequired,
  width: PropTypes.number.isRequired,
  height: PropTypes.number.isRequired,
  blurBackground: PropTypes.bool
};

PaperPicture.defaultProps = {
  blurBackground: false
};

export default PaperPicture;
