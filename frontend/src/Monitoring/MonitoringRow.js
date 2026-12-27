import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Icon from 'Components/Icon';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import VirtualTableSelectCell from 'Components/Table/Cells/VirtualTableSelectCell';
import ResearcherNameLink from 'Researcher/ResearcherNameLink';
import { getResearcherStatusDetails } from 'Researcher/ResearcherStatus';
import MonitoringWork from './MonitoringWork';
import styles from './MonitoringRow.css';

class MonitoringRow extends Component {

  //
  // Render

  render() {
    const {
      researcherId,
      status,
      titleSlug,
      researcherName,
      monitored,
      works,
      isSaving,
      isSelected,
      onSelectedChange,
      onResearcherMonitoredPress,
      onWorkMonitoredPress
    } = this.props;

    const statusDetails = getResearcherStatusDetails(status);

    return (
      <>
        <VirtualTableSelectCell
          className={styles.selectCell}
          id={researcherId}
          isSelected={isSelected}
          onSelectedChange={onSelectedChange}
          isDisabled={false}
        />

        <VirtualTableRowCell className={styles.monitored}>
          <MonitorToggleButton
            monitored={monitored}
            size={14}
            isSaving={isSaving}
            onPress={onResearcherMonitoredPress}
          />
        </VirtualTableRowCell>

        <VirtualTableRowCell className={styles.status}>
          <Icon
            className={styles.statusIcon}
            name={statusDetails.icon}
            title={statusDetails.title}
          />
        </VirtualTableRowCell>

        <VirtualTableRowCell className={styles.title}>
          <ResearcherNameLink
            titleSlug={titleSlug}
            researcherName={researcherName}
          />
        </VirtualTableRowCell>

        <VirtualTableRowCell className={styles.works}>
          {
            works.map((work) => {
              return (
                <MonitoringWork
                  key={work.id}
                  {...work}
                  onWorkMonitoredPress={onWorkMonitoredPress}
                />
              );
            })
          }
        </VirtualTableRowCell>
      </>
    );
  }
}

MonitoringRow.propTypes = {
  researcherId: PropTypes.number.isRequired,
  status: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired,
  monitored: PropTypes.bool.isRequired,
  works: PropTypes.arrayOf(PropTypes.object).isRequired,
  isSaving: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool,
  onSelectedChange: PropTypes.func.isRequired,
  onResearcherMonitoredPress: PropTypes.func.isRequired,
  onWorkMonitoredPress: PropTypes.func.isRequired
};

MonitoringRow.defaultProps = {
  isSaving: false
};

export default MonitoringRow;
