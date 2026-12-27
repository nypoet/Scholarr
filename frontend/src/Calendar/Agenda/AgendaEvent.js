import classNames from 'classnames';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { getPublicationDay } from 'Calendar/calendarDates';
import CalendarEntryLabel from 'Calendar/Events/CalendarEntryLabel';
import CalendarEventQueueDetails from 'Calendar/Events/CalendarEventQueueDetails';
import getStatusStyle from 'Calendar/getStatusStyle';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './AgendaEvent.css';

class AgendaEvent extends Component {
  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isDetailsModalOpen: false
    };
  }

  //
  // Listeners

  onPress = () => {
    this.setState({ isDetailsModalOpen: true });
  };

  onDetailsModalClose = () => {
    this.setState({ isDetailsModalOpen: false });
  };

  //
  // Render

  render() {
    const {
      id,
      researcher,
      researcherMonitored,
      title,
      titleSlug,
      entry,
      day,
      monitored,
      statistics,
      grabbed,
      queueItem,
      showDate,
      longDateFormat,
      colorImpairedMode
    } = this.props;

    const startTime = getPublicationDay(this.props);
    const downloading = !!(queueItem || grabbed);
    const isMonitored = researcherMonitored && monitored;
    const statusStyle = getStatusStyle(id, downloading, startTime, isMonitored, statistics.percentOfWorks);

    return (
      <div>
        <Link
          className={styles.event}
          component="div"
          onPress={this.onPress}
        >
          <div className={styles.date}>
            {
              showDate &&
                day.format(longDateFormat)
            }
          </div>

          <div
            className={classNames(
              styles.eventWrapper,
              styles[statusStyle],
              colorImpairedMode && 'colorImpaired'
            )}
          />

          <div className={styles.researcherName}>
            <Link to={`/researcher/${researcher.titleSlug}`}>
              {researcher.researcherName}
            </Link>
          </div>

          <div className={styles.workSeparator}> - </div>

          <div className={styles.workTitle}>
            <CalendarEntryLabel entry={entry} />
            <Link to={`/work/${titleSlug}`}>
              {title}
            </Link>
          </div>

          {
            !!queueItem &&
              <CalendarEventQueueDetails
                {...queueItem}
              />
          }

          {
            !queueItem && grabbed &&
              <Icon
                name={icons.DOWNLOADING}
                title={translate('BookIsDownloading')}
              />
          }
        </Link>
      </div>
    );
  }
}

AgendaEvent.propTypes = {
  id: PropTypes.number.isRequired,
  researcher: PropTypes.object.isRequired,
  researcherMonitored: PropTypes.bool.isRequired,
  title: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  workType: PropTypes.string.isRequired,
  releaseDate: PropTypes.string.isRequired,
  entry: PropTypes.object.isRequired,
  day: PropTypes.object.isRequired,
  monitored: PropTypes.bool.isRequired,
  statistics: PropTypes.object.isRequired,
  grabbed: PropTypes.bool,
  queueItem: PropTypes.object,
  showDate: PropTypes.bool.isRequired,
  colorImpairedMode: PropTypes.bool.isRequired,
  longDateFormat: PropTypes.string.isRequired
};

AgendaEvent.defaultProps = {
  statistics: {
    percentOfWorks: 0
  }
};

export default AgendaEvent;
