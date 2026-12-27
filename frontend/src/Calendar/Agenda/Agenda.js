import PropTypes from 'prop-types';
import React from 'react';
import { listEntries } from 'Calendar/calendarDates';
import translate from 'Utilities/String/translate';
import AgendaEventConnector from './AgendaEventConnector';
import styles from './Agenda.css';

function Agenda(props) {
  const {
    items,
    selectedFilterKey
  } = props;

  if (!items.length) {
    return (
      <div className={styles.agenda}>
        {selectedFilterKey === 'all' ? translate('CalendarNoWorks') : translate('CalendarNoMonitoredWorks')}
      </div>
    );
  }

  return (
    <div className={styles.agenda}>
      {
        listEntries(items).map(({ key, work, entry, day }, index, entries) => {
          const showDate = index === 0 || !entries[index - 1].day.isSame(day, 'day');

          return (
            <AgendaEventConnector
              key={key}
              workId={work.id}
              entry={entry}
              day={day}
              showDate={showDate}
              {...work}
            />
          );
        })
      }
    </div>
  );
}

Agenda.propTypes = {
  items: PropTypes.arrayOf(PropTypes.object).isRequired,
  selectedFilterKey: PropTypes.string.isRequired
};

export default Agenda;
