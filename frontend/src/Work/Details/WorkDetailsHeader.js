import moment from 'moment';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import TextTruncate from 'react-text-truncate';
import HeaderTitle from 'Components/HeaderTitle';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import Measure from 'Components/Measure';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import Tooltip from 'Components/Tooltip/Tooltip';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import ResearcherNameLink from 'Researcher/ResearcherNameLink';
import fonts from 'Styles/Variables/fonts';
import formatBytes from 'Utilities/Number/formatBytes';
import stripHtml from 'Utilities/String/stripHtml';
import translate from 'Utilities/String/translate';
import OpenAccessLabel from 'Work/OpenAccessLabel';
import { arxivUrl, citationCount, doiUrl, workTypeName } from 'Work/paperFields';
import PaperPicture from 'Work/PaperPicture';
import WorkDetailsAuthors from './WorkDetailsAuthors';
import WorkDetailsCitekey from './WorkDetailsCitekey';
import WorkDetailsLinks from './WorkDetailsLinks';
import WorkDetailsMerged from './WorkDetailsMerged';
import styles from './WorkDetailsHeader.css';

const defaultFontSize = parseInt(fonts.defaultFontSize);
const lineHeight = parseFloat(fonts.lineHeight);

function getFanartUrl(images) {
  return images.find((x) => x.coverType === 'fanart')?.url;
}

class WorkDetailsHeader extends Component {

  //
  // Lifecycle

  constructor(props) {
    super(props);

    this.state = {
      overviewHeight: 0,
      titleWidth: 0
    };
  }

  //
  // Listeners

  onOverviewMeasure = ({ height }) => {
    this.setState({ overviewHeight: height });
  };

  onTitleMeasure = ({ width }) => {
    this.setState({ titleWidth: width });
  };

  //
  // Render

  render() {
    const {
      id,
      width,
      titleSlug,
      title,
      collectionTitle,
      pageCount,
      overview,
      statistics = {},
      monitored,
      releaseDate,
      workType,
      doi,
      arxivId,
      venueName,
      citationCount: citations,
      isRetracted,
      openAccessStatus,
      citekey,
      links,
      isSaving,
      shortDateFormat,
      researcher,
      authors,
      authorsTruncated,
      mergedPreprints,
      isSmallScreen,
      onMonitorTogglePress
    } = this.props;

    const {
      overviewHeight,
      titleWidth
    } = this.state;

    const fanartUrl = getFanartUrl(researcher.images);
    const titleWidthAvailable = titleWidth - (isSmallScreen ? 85 : 160);

    return (
      <div className={styles.header} style={{ width }}>
        <div
          className={styles.backdrop}
          style={
            fanartUrl ?
              { backgroundImage: `url(${fanartUrl})` } :
              null
          }
        >
          <div className={styles.backdropOverlay} />
        </div>

        <div className={styles.headerContent}>
          <PaperPicture
            className={styles.cover}
            paper={this.props}
            width={160}
            height={250}
          />

          <div className={styles.info}>
            <Measure
              className={styles.titleRow}
              onMeasure={this.onTitleMeasure}
            >
              <div className={styles.titleContainer}>
                <div className={styles.toggleMonitoredContainer}>
                  <MonitorToggleButton
                    className={styles.monitorToggleButton}
                    monitored={monitored}
                    isSaving={isSaving}
                    size={isSmallScreen ? 30 : 40}
                    onPress={onMonitorTogglePress}
                  />
                </div>

                <div className={styles.title} style={{ width: titleWidthAvailable }}>
                  <HeaderTitle text={title} />
                </div>

              </div>
            </Measure>

            <div className={styles.details}>
              {
                venueName &&
                  <div className={styles.venue}>
                    {venueName}
                  </div>
              }

              {
                collectionTitle &&
                  <div>
                    {collectionTitle}
                  </div>
              }

              {
                !!authors?.length &&
                  <WorkDetailsAuthors
                    authors={authors}
                    isTruncated={authorsTruncated}
                  />
              }

              <div>
                {
                  !authors?.length &&
                    <ResearcherNameLink
                      className={styles.researcherLink}
                      titleSlug={researcher.titleSlug}
                      researcherName={researcher.researcherName}
                    />
                }

                {
                  !!pageCount &&
                    <span className={styles.duration}>
                      {translate(pageCount === 1 ? 'CountPagesOne' : 'CountPages', { count: pageCount })}
                    </span>
                }

                <span>
                  {citationCount(citations)}
                </span>
              </div>
            </div>

            <div className={styles.detailsLabels}>
              {
                isRetracted &&
                  <Label
                    className={styles.detailsLabel}
                    kind={kinds.DANGER}
                    size={sizes.LARGE}
                  >
                    <Icon
                      name={icons.WARNING}
                      size={17}
                    />

                    <span className={styles.labelText}>
                      {translate('Retracted')}
                    </span>
                  </Label>
              }

              {
                releaseDate &&
                  <Label
                    className={styles.detailsLabel}
                    size={sizes.LARGE}
                  >
                    <Icon
                      name={icons.CALENDAR}
                      size={17}
                    />

                    <span className={styles.sizeOnDisk}>
                      {
                        moment(releaseDate).format(shortDateFormat)
                      }
                    </span>
                  </Label>
              }

              {
                workType &&
                  <Label
                    className={styles.detailsLabel}
                    size={sizes.LARGE}
                  >
                    <span className={styles.plainLabelText}>
                      {workTypeName(workType)}
                    </span>
                  </Label>
              }

              <OpenAccessLabel
                className={styles.detailsLabel}
                textClassName={styles.plainLabelText}
                status={openAccessStatus}
                size={sizes.LARGE}
              />

              {
                doi &&
                  <Link to={doiUrl(doi)}>
                    <Label
                      className={styles.detailsLabel}
                      size={sizes.LARGE}
                    >
                      <Icon
                        name={icons.EXTERNAL_LINK}
                        size={17}
                      />

                      <span className={styles.labelText}>
                        {translate('DoiLabel', { doi })}
                      </span>
                    </Label>
                  </Link>
              }

              {
                arxivId &&
                  <Link to={arxivUrl(arxivId)}>
                    <Label
                      className={styles.detailsLabel}
                      size={sizes.LARGE}
                    >
                      <Icon
                        name={icons.EXTERNAL_LINK}
                        size={17}
                      />

                      <span className={styles.labelText}>
                        {translate('ArxivLabel', { arxivId })}
                      </span>
                    </Label>
                  </Link>
              }

              {
                citekey &&
                  <WorkDetailsCitekey citekey={citekey} />
              }

              <Label
                className={styles.detailsLabel}
                size={sizes.LARGE}
              >
                <Icon
                  name={icons.DRIVE}
                  size={17}
                />

                <span className={styles.sizeOnDisk}>
                  {
                    formatBytes(statistics.sizeOnDisk)
                  }
                </span>
              </Label>

              <Label
                className={styles.detailsLabel}
                size={sizes.LARGE}
              >
                <Icon
                  name={monitored ? icons.MONITORED : icons.UNMONITORED}
                  size={17}
                />

                <span className={styles.qualityProfileName}>
                  {monitored ? translate('Monitored') : translate('Unmonitored')}
                </span>
              </Label>

              <Tooltip
                anchor={
                  <Label
                    className={styles.detailsLabel}
                    size={sizes.LARGE}
                  >
                    <Icon
                      name={icons.EXTERNAL_LINK}
                      size={17}
                    />

                    <span className={styles.links}>
                      {translate('Links')}
                    </span>
                  </Label>
                }
                tooltip={
                  <WorkDetailsLinks
                    titleSlug={titleSlug}
                    links={links}
                  />
                }
                kind={kinds.INVERSE}
                position={tooltipPositions.BOTTOM}
              />

            </div>

            {
              !!mergedPreprints?.length &&
                <WorkDetailsMerged
                  workId={id}
                  title={title}
                  preprints={mergedPreprints}
                />
            }

            <Measure
              onMeasure={this.onOverviewMeasure}
              className={styles.overview}
            >
              <TextTruncate
                line={Math.floor(overviewHeight / (defaultFontSize * lineHeight))}
                text={stripHtml(overview)}
              />
            </Measure>
          </div>
        </div>
      </div>
    );
  }
}

WorkDetailsHeader.propTypes = {
  id: PropTypes.number.isRequired,
  width: PropTypes.number.isRequired,
  titleSlug: PropTypes.string.isRequired,
  title: PropTypes.string.isRequired,
  collectionTitle: PropTypes.string.isRequired,
  pageCount: PropTypes.number,
  overview: PropTypes.string,
  statistics: PropTypes.object.isRequired,
  releaseDate: PropTypes.string.isRequired,
  workType: PropTypes.string,
  doi: PropTypes.string,
  arxivId: PropTypes.string,
  venueName: PropTypes.string,
  citationCount: PropTypes.number,
  isRetracted: PropTypes.bool,
  openAccessStatus: PropTypes.string,
  citekey: PropTypes.string,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  links: PropTypes.arrayOf(PropTypes.object).isRequired,
  monitored: PropTypes.bool.isRequired,
  shortDateFormat: PropTypes.string.isRequired,
  isSaving: PropTypes.bool.isRequired,
  researcher: PropTypes.object,
  authors: PropTypes.arrayOf(PropTypes.object),
  authorsTruncated: PropTypes.bool,
  mergedPreprints: PropTypes.arrayOf(PropTypes.object),
  isSmallScreen: PropTypes.bool.isRequired,
  onMonitorTogglePress: PropTypes.func.isRequired
};

WorkDetailsHeader.defaultProps = {
  isSaving: false
};

export default WorkDetailsHeader;
