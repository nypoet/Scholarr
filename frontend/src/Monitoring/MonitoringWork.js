import classNames from 'classnames';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import translate from 'Utilities/String/translate';
import styles from './MonitoringWork.css';

class MonitoringWork extends Component {

  //
  // Listeners

  onWorkMonitoredPress = () => {
    const {
      id,
      monitored
    } = this.props;

    this.props.onWorkMonitoredPress(id, !monitored);
  };

  //
  // Render

  render() {
    const {
      title,
      disambiguation,
      monitored,
      statistics = {},
      isSaving
    } = this.props;

    const {
      workCount = 0,
      workFileCount = 0,
      totalWorkCount = 0,
      percentOfWorks = 0
    } = statistics;

    return (
      <div className={styles.work}>
        <div className={styles.info}>
          <MonitorToggleButton
            monitored={monitored}
            isSaving={isSaving}
            onPress={this.onWorkMonitoredPress}
          />

          <span>
            {
              disambiguation ? `${title} (${disambiguation})` : `${title}`
            }
          </span>
        </div>

        <div
          className={classNames(
            styles.works,
            percentOfWorks < 100 && monitored && styles.missingWanted,
            percentOfWorks === 100 && styles.allWorks
          )}
          title={translate('BookProgressBarText', {
            workCount: workFileCount ? workCount : 0,
            workFileCount,
            totalWorkCount
          })}
        >
          {
            totalWorkCount === 0 ? '0/0' : `${workFileCount ? workCount : 0}/${totalWorkCount}`
          }
        </div>
      </div>
    );
  }
}

MonitoringWork.propTypes = {
  id: PropTypes.number.isRequired,
  title: PropTypes.string.isRequired,
  disambiguation: PropTypes.string,
  monitored: PropTypes.bool.isRequired,
  statistics: PropTypes.object.isRequired,
  isSaving: PropTypes.bool.isRequired,
  onWorkMonitoredPress: PropTypes.func.isRequired
};

MonitoringWork.defaultProps = {
  isSaving: false,
  statistics: {
    workFileCount: 0,
    totalWorkCount: 0,
    percentOfWorks: 0
  }
};

export default MonitoringWork;
