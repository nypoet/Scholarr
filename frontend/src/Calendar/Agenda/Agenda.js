import PropTypes from 'prop-types';
import React from 'react';
import { getCalendarDay, sortNewestFirst } from 'Calendar/calendarDates';
import translate from 'Utilities/String/translate';
import AgendaEventConnector from './AgendaEventConnector';
import styles from './Agenda.css';

function Agenda(props) {
  const {
    items,
    options,
    selectedFilterKey
  } = props;

  const { dateBy } = options;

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
        sortNewestFirst(items, dateBy).map((item, index, sorted) => {
          const day = getCalendarDay(item, dateBy);
          const showDate = index === 0 ||
            !getCalendarDay(sorted[index - 1], dateBy).isSame(day, 'day');

          return (
            <AgendaEventConnector
              key={item.id}
              bookId={item.id}
              day={day}
              showDate={showDate}
              {...item}
            />
          );
        })
      }
    </div>
  );
}

Agenda.propTypes = {
  items: PropTypes.arrayOf(PropTypes.object).isRequired,
  options: PropTypes.object.isRequired,
  selectedFilterKey: PropTypes.string.isRequired
};

export default Agenda;
