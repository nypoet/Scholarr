import classNames from 'classnames';
import PropTypes from 'prop-types';
import React, { useState } from 'react';
import { useSelector } from 'react-redux';
import { cardAuthors, cardContent, defaultDesign, titleSize, venueColor } from './cardDesign';
import { workTypeName } from './paperFields';
import styles from './PaperCard.css';

const lineWidths = [100, 96, 99, 93, 100, 97, 60, 0, 100, 94, 98, 96, 100, 95, 97, 45, 0, 99, 95, 100, 93, 98, 60];

function PaperCard({ className, paper, width, height }) {
  const { paperCardDesign, showFiguresOnCards } = useSelector((state) => state.settings.ui.item);
  const design = paperCardDesign || defaultDesign;
  const [failedUrl, setFailedUrl] = useState(null);
  const { title, authors, authorsTruncated, researcher, venueName, releaseDate, workType, figureUrl } = paper;

  const content = cardContent(width);
  const isFull = content === 'full';
  // Dates are sent as 2026-11-26T00:00:00Z; a Date would move January 1 to the year before
  const year = releaseDate?.slice(0, 4);
  // A figure from the paper's PDF, in place of the grey lines (#121)
  const hasFigure = isFull && design === 'firstPage' && showFiguresOnCards && !!figureUrl && figureUrl !== failedUrl;
  // The figure needs their room
  const names = hasFigure ? '' : cardAuthors(authors, authorsTruncated) || researcher?.researcherName;

  const style = {
    width: `${width}px`,
    height: `${height}px`,
    fontSize: `${width / 16}px`
  };

  if (design === 'journalCover') {
    style.backgroundColor = venueColor(venueName);
  }

  return (
    <div
      className={classNames(styles.card, styles[design], className)}
      style={style}
    >
      {
        isFull && design !== 'plainDark' &&
          <div className={styles.header}>
            <span className={styles.venue}>{venueName}</span>
            {design === 'firstPage' && <span>{year}</span>}
          </div>
      }

      {
        content !== 'design' &&
          <div
            className={styles.title}
            style={{ fontSize: `${titleSize(title) * (isFull ? 1 : 1.2)}em` }}
          >
            {title}
          </div>
      }

      {
        isFull && !!names &&
          <div className={styles.authors}>{names}</div>
      }

      {
        hasFigure &&
          <div className={styles.figureContainer}>
            <img
              className={styles.figure}
              src={figureUrl}
              alt=""
              onError={() => setFailedUrl(figureUrl)}
            />
          </div>
      }

      {
        design === 'firstPage' && !hasFigure &&
          <div className={styles.lines}>
            {
              lineWidths.map((lineWidth, index) => (
                <div
                  key={index}
                  className={styles.line}
                  style={{ width: `${lineWidth}%` }}
                />
              ))
            }
          </div>
      }

      {
        isFull && design === 'journalCover' &&
          <div className={styles.footer}>
            <span>{workTypeName(workType)}</span>
            <span>{year}</span>
          </div>
      }

      {
        isFull && design === 'plainDark' &&
          <div className={styles.footer}>
            <div className={styles.venue}>{venueName}</div>
            <div className={styles.year}>{year}</div>
          </div>
      }
    </div>
  );
}

PaperCard.propTypes = {
  className: PropTypes.string,
  paper: PropTypes.object.isRequired,
  width: PropTypes.number.isRequired,
  height: PropTypes.number.isRequired
};

export default PaperCard;
