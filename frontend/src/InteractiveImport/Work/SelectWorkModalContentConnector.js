import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import {
  clearInteractiveImportWorks,
  fetchInteractiveImportWorks,
  saveInteractiveImportItem,
  setInteractiveImportWorksSort,
  updateInteractiveImportItem } from 'Store/Actions/interactiveImportActions';
import createClientSideCollectionSelector from 'Store/Selectors/createClientSideCollectionSelector';
import SelectWorkModalContent from './SelectWorkModalContent';

function createMapStateToProps() {
  return createSelector(
    createClientSideCollectionSelector('interactiveImport.works'),
    (works) => {
      return works;
    }
  );
}

const mapDispatchToProps = {
  fetchInteractiveImportWorks,
  setInteractiveImportWorksSort,
  clearInteractiveImportWorks,
  updateInteractiveImportItem,
  saveInteractiveImportItem
};

class SelectWorkModalContentConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    const {
      researcherId
    } = this.props;

    this.props.fetchInteractiveImportWorks({ researcherId });
  }

  componentWillUnmount() {
    // This clears the works for the queue and hides the queue
    // We'll need another place to store works for manual import
    this.props.clearInteractiveImportWorks();
  }

  //
  // Listeners

  onSortPress = (sortKey, sortDirection) => {
    this.props.setInteractiveImportWorksSort({ sortKey, sortDirection });
  };

  onWorkSelect = (workId) => {
    const work = _.find(this.props.items, { id: workId });

    const ids = this.props.ids;

    ids.forEach((id) => {
      this.props.updateInteractiveImportItem({
        id,
        work,
        foreignVersionId: undefined,
        rejections: []
      });
    });

    this.props.saveInteractiveImportItem({ ids });

    this.props.onModalClose(true);
  };

  //
  // Render

  render() {
    return (
      <SelectWorkModalContent
        {...this.props}
        onSortPress={this.onSortPress}
        onWorkSelect={this.onWorkSelect}
      />
    );
  }
}

SelectWorkModalContentConnector.propTypes = {
  ids: PropTypes.arrayOf(PropTypes.number).isRequired,
  researcherId: PropTypes.number.isRequired,
  items: PropTypes.arrayOf(PropTypes.object).isRequired,
  fetchInteractiveImportWorks: PropTypes.func.isRequired,
  setInteractiveImportWorksSort: PropTypes.func.isRequired,
  clearInteractiveImportWorks: PropTypes.func.isRequired,
  saveInteractiveImportItem: PropTypes.func.isRequired,
  updateInteractiveImportItem: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(SelectWorkModalContentConnector);
