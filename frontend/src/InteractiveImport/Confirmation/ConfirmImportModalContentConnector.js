import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { clearInteractiveImportWorkFiles, fetchInteractiveImportWorkFiles } from 'Store/Actions/interactiveImportActions';
import createClientSideCollectionSelector from 'Store/Selectors/createClientSideCollectionSelector';
import ConfirmImportModalContent from './ConfirmImportModalContent';

function createMapStateToProps() {
  return createSelector(
    createClientSideCollectionSelector('interactiveImport.workFiles'),
    (workFiles) => {
      return workFiles;
    }
  );
}

const mapDispatchToProps = {
  fetchInteractiveImportWorkFiles,
  clearInteractiveImportWorkFiles
};

class ConfirmImportModalContentConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    const {
      works
    } = this.props;

    this.props.fetchInteractiveImportWorkFiles({ workId: works.map((x) => x.id) });
  }

  componentWillUnmount() {
    this.props.clearInteractiveImportWorkFiles();
  }

  //
  // Render

  render() {
    return (
      <ConfirmImportModalContent
        {...this.props}
      />
    );
  }
}

ConfirmImportModalContentConnector.propTypes = {
  works: PropTypes.arrayOf(PropTypes.object).isRequired,
  items: PropTypes.arrayOf(PropTypes.object).isRequired,
  fetchInteractiveImportWorkFiles: PropTypes.func.isRequired,
  clearInteractiveImportWorkFiles: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(ConfirmImportModalContentConnector);
