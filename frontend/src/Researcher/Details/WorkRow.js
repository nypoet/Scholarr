import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Icon from 'Components/Icon';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import RelativeDateCellConnector from 'Components/Table/Cells/RelativeDateCellConnector';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import IndexerFlags from 'Work/IndexerFlags';
import { paperFieldNames } from 'Work/paperFieldColumns';
import PaperFieldValue from 'Work/PaperFieldValue';
import RetractedMarker from 'Work/RetractedMarker';
import WorkSearchCellConnector from 'Work/WorkSearchCellConnector';
import WorkTitleLink from 'Work/WorkTitleLink';
import WorkStatus from './WorkStatus';
import styles from './WorkRow.css';

class WorkRow extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isDetailsModalOpen: false,
      isEditWorkModalOpen: false
    };
  }

  //
  // Listeners

  onManualSearchPress = () => {
    this.setState({ isDetailsModalOpen: true });
  };

  onDetailsModalClose = () => {
    this.setState({ isDetailsModalOpen: false });
  };

  onEditWorkPress = () => {
    this.setState({ isEditWorkModalOpen: true });
  };

  onEditWorkModalClose = () => {
    this.setState({ isEditWorkModalOpen: false });
  };

  onMonitorWorkPress = (monitored, options) => {
    this.props.onMonitorWorkPress(this.props.id, monitored, options);
  };

  //
  // Render

  render() {
    const {
      id,
      researcherId,
      monitored,
      releaseDate,
      title,
      collectionTitle,
      researcherName,
      position,
      pageCount,
      isRetracted,
      isSaving,
      researcherMonitored,
      titleSlug,
      workFiles,
      indexerFlags,
      isEditorActive,
      isSelected,
      onSelectedChange,
      columns
    } = this.props;

    const workFile = workFiles[0];
    const isAvailable = Date.parse(releaseDate) < new Date();

    return (
      <TableRow>
        {
          columns.map((column) => {
            const {
              name,
              isVisible
            } = column;

            if (!isVisible) {
              return null;
            }

            if (isEditorActive && name === 'select') {
              return (
                <TableSelectCell
                  key={name}
                  id={id}
                  isSelected={isSelected}
                  isDisabled={false}
                  onSelectedChange={onSelectedChange}
                />
              );
            }

            if (name === 'monitored') {
              return (
                <TableRowCell
                  key={name}
                  className={styles.monitored}
                >
                  <MonitorToggleButton
                    monitored={monitored}
                    isDisabled={!researcherMonitored}
                    isSaving={isSaving}
                    onPress={this.onMonitorWorkPress}
                  />
                </TableRowCell>
              );
            }

            if (name === 'title') {
              return (
                <TableRowCell
                  key={name}
                  className={styles.title}
                >
                  <RetractedMarker isRetracted={isRetracted} />

                  <WorkTitleLink
                    titleSlug={titleSlug}
                    title={title}
                  />
                </TableRowCell>
              );
            }

            if (name === 'collection') {
              return (
                <TableRowCell
                  key={name}
                  className={styles.title}
                >
                  {collectionTitle || ''}
                </TableRowCell>
              );
            }

            if (name === 'position') {
              return (
                <TableRowCell
                  key={name}
                  className={styles.position}
                >
                  {position || ''}
                </TableRowCell>
              );
            }

            if (paperFieldNames.includes(name)) {
              return (
                <TableRowCell
                  key={name}
                  className={styles[name]}
                >
                  <PaperFieldValue
                    name={name}
                    work={this.props}
                  />
                </TableRowCell>
              );
            }

            if (name === 'releaseDate') {
              return (
                <RelativeDateCellConnector
                  className={styles.releaseDate}
                  key={name}
                  date={releaseDate}
                />
              );
            }

            if (name === 'pageCount') {
              return (
                <TableRowCell
                  key={name}
                  className={styles.pageCount}
                >
                  {pageCount || ''}
                </TableRowCell>
              );
            }

            if (name === 'indexerFlags') {
              return (
                <TableRowCell
                  key={name}
                  className={styles.indexerFlags}
                >
                  {indexerFlags ? (
                    <Popover
                      anchor={<Icon name={icons.FLAG} kind={kinds.PRIMARY} />}
                      title={translate('IndexerFlags')}
                      body={<IndexerFlags indexerFlags={indexerFlags} />}
                      position={tooltipPositions.LEFT}
                    />
                  ) : null}
                </TableRowCell>
              );
            }

            if (name === 'status') {
              return (
                <TableRowCell
                  key={name}
                  className={styles.status}
                >
                  <WorkStatus
                    isAvailable={isAvailable}
                    monitored={monitored}
                    workFile={workFile}
                  />
                </TableRowCell>
              );
            }

            if (name === 'actions') {
              return (
                <WorkSearchCellConnector
                  key={name}
                  workId={id}
                  researcherId={researcherId}
                  workTitle={title}
                  researcherName={researcherName}
                />
              );
            }
            return null;
          })
        }
      </TableRow>
    );
  }
}

WorkRow.propTypes = {
  id: PropTypes.number.isRequired,
  researcherId: PropTypes.number.isRequired,
  monitored: PropTypes.bool.isRequired,
  releaseDate: PropTypes.string,
  title: PropTypes.string.isRequired,
  collectionTitle: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired,
  position: PropTypes.string,
  pageCount: PropTypes.number,
  isRetracted: PropTypes.bool,
  indexerFlags: PropTypes.number.isRequired,
  titleSlug: PropTypes.string.isRequired,
  isSaving: PropTypes.bool,
  researcherMonitored: PropTypes.bool.isRequired,
  workFiles: PropTypes.arrayOf(PropTypes.object).isRequired,
  isEditorActive: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool,
  onSelectedChange: PropTypes.func.isRequired,
  columns: PropTypes.arrayOf(PropTypes.object).isRequired,
  onMonitorWorkPress: PropTypes.func.isRequired
};

WorkRow.defaultProps = {
  indexerFlags: 0
};

export default WorkRow;
