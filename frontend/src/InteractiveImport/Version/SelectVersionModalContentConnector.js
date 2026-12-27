import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import {
  saveInteractiveImportItem,
  updateInteractiveImportItem } from 'Store/Actions/interactiveImportActions';
import { clearVersions, fetchVersions } from 'Store/Actions/versionActions';
import { registerPagePopulator, unregisterPagePopulator } from 'Utilities/pagePopulator';
import SelectVersionModalContent from './SelectVersionModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.versions,
    (versions) => {
      const {
        isFetching,
        isPopulated,
        error
      } = versions;

      return {
        isFetching,
        isPopulated,
        error
      };
    }
  );
}

const mapDispatchToProps = {
  fetchVersions,
  clearVersions,
  updateInteractiveImportItem,
  saveInteractiveImportItem
};

class SelectVersionModalContentConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    registerPagePopulator(this.populate);
    this.populate();
  }

  componentWillUnmount() {
    unregisterPagePopulator(this.populate);
    this.unpopulate();
  }
  //
  // Control

  populate = () => {
    const workId = this.props.works.map((b) => b.work.id);

    this.props.fetchVersions({ workId });
  };

  unpopulate = () => {
    this.props.clearVersions();
  };

  //
  // Listeners

  onVersionSelect = (workId, foreignVersionId) => {
    const ids = this.props.importIdsByWork[workId];

    ids.forEach((id) => {
      this.props.updateInteractiveImportItem({
        id,
        foreignVersionId,
        disableReleaseSwitching: true,
        tracks: [],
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
      <SelectVersionModalContent
        {...this.props}
        onVersionSelect={this.onVersionSelect}
      />
    );
  }
}

SelectVersionModalContentConnector.propTypes = {
  importIdsByWork: PropTypes.object.isRequired,
  works: PropTypes.arrayOf(PropTypes.object).isRequired,
  fetchVersions: PropTypes.func.isRequired,
  clearVersions: PropTypes.func.isRequired,
  updateInteractiveImportItem: PropTypes.func.isRequired,
  saveInteractiveImportItem: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(SelectVersionModalContentConnector);
