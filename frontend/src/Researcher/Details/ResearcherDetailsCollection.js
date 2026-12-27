import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Icon from 'Components/Icon';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { icons, sortDirections } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import getToggledRange from 'Utilities/Table/getToggledRange';
import WorkRowConnector from './WorkRowConnector';
import styles from './ResearcherDetailsCollection.css';

class ResearcherDetailsCollection extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isOrganizeModalOpen: false,
      isManageWorksOpen: false,
      lastToggledWork: null
    };
  }

  componentDidMount() {
    this._expandByDefault();
  }

  componentDidUpdate(prevProps) {
    const {
      researcherId
    } = this.props;

    if (prevProps.researcherId !== researcherId) {
      this._expandByDefault();
      return;
    }
  }

  //
  // Control

  _expandByDefault() {
    const {
      id,
      onExpandPress
    } = this.props;

    onExpandPress(id, true);
  }

  isCollectionMonitored(collection) {
    return collection.items.every((work) => work.monitored);
  }

  isCollectionSaving(collection) {
    return collection.items.some((work) => work.isSaving);
  }

  //
  // Listeners

  onExpandPress = () => {
    const {
      id,
      isExpanded
    } = this.props;

    this.props.onExpandPress(id, !isExpanded);
  };

  onMonitorWorkPress = (workId, monitored, { shiftKey }) => {
    const lastToggled = this.state.lastToggledWork;
    const workIds = [workId];

    if (shiftKey && lastToggled) {
      const { lower, upper } = getToggledRange(this.props.items, workId, lastToggled);
      const items = this.props.items;

      for (let i = lower; i < upper; i++) {
        workIds.push(items[i].id);
      }
    }

    this.setState({ lastToggledWork: workId });

    this.props.onMonitorWorkPress(_.uniq(workIds), monitored);
  };

  onMonitorCollectionPress = (monitored, { shiftKey }) => {
    const workIds = this.props.items.map((work) => work.id);

    this.props.onMonitorWorkPress(_.uniq(workIds), monitored);
  };

  //
  // Render

  render() {
    const {
      label,
      items,
      positionMap,
      columns,
      isExpanded,
      sortKey,
      sortDirection,
      onSortPress,
      isSmallScreen,
      onTableOptionChange,
      researcherMonitored
    } = this.props;

    return (
      <div
        className={styles.workType}
      >
        <div className={styles.collectionTitle}>
          <MonitorToggleButton
            size={24}
            monitored={this.isCollectionMonitored(this.props)}
            isDisabled={!researcherMonitored}
            isSaving={this.isCollectionSaving(this.props)}
            onPress={this.onMonitorCollectionPress}
          />

          <Link
            className={styles.expandButton}
            onPress={this.onExpandPress}
          >
            <div className={styles.header}>
              <div className={styles.left}>
                {
                  <div>
                    <span className={styles.workTypeLabel}>
                      {label}
                    </span>

                    <span className={styles.workCount}>
                      ({items.length} Works)
                    </span>
                  </div>
                }

              </div>

              <Icon
                className={styles.expandButtonIcon}
                name={isExpanded ? icons.COLLAPSE : icons.EXPAND}
                title={isExpanded ? translate('IsExpandedHideBooks') : translate('IsExpandedShowBooks')}
                size={24}
              />

              {
                !isSmallScreen &&
                  <span>&nbsp;</span>
              }

            </div>
          </Link>
        </div>

        <div>
          {
            isExpanded &&
              <div className={styles.works}>
                <Table
                  columns={columns}
                  sortKey={sortKey}
                  sortDirection={sortDirection}
                  onSortPress={onSortPress}
                  onTableOptionChange={onTableOptionChange}
                >
                  <TableBody>
                    {
                      items.map((item) => {
                        return (
                          <WorkRowConnector
                            key={item.id}
                            columns={columns}
                            {...item}
                            position={positionMap[item.id]}
                            onMonitorWorkPress={this.onMonitorWorkPress}
                          />
                        );
                      })
                    }
                  </TableBody>
                </Table>

                <div className={styles.collapseButtonContainer}>
                  <IconButton
                    iconClassName={styles.collapseButtonIcon}
                    name={icons.COLLAPSE}
                    size={20}
                    title={translate('HideBooks')}
                    onPress={this.onExpandPress}
                  />
                </div>
              </div>
          }
        </div>
      </div>
    );
  }
}

ResearcherDetailsCollection.propTypes = {
  id: PropTypes.number.isRequired,
  researcherId: PropTypes.number.isRequired,
  label: PropTypes.string.isRequired,
  sortKey: PropTypes.string,
  sortDirection: PropTypes.oneOf(sortDirections.all),
  items: PropTypes.arrayOf(PropTypes.object).isRequired,
  positionMap: PropTypes.object.isRequired,
  columns: PropTypes.arrayOf(PropTypes.object).isRequired,
  isExpanded: PropTypes.bool,
  isSmallScreen: PropTypes.bool.isRequired,
  onTableOptionChange: PropTypes.func.isRequired,
  onExpandPress: PropTypes.func.isRequired,
  onSortPress: PropTypes.func.isRequired,
  onMonitorWorkPress: PropTypes.func.isRequired,
  uiSettings: PropTypes.object.isRequired,
  researcherMonitored: PropTypes.bool.isRequired
};

export default ResearcherDetailsCollection;
