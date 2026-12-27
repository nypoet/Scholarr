/* eslint max-params: 0 */
import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { fetchQualityProfileSchema } from 'Store/Actions/settingsActions';
import { deleteWorkFile, deleteWorkFiles, setWorkFilesSort, updateWorkFiles } from 'Store/Actions/workFileActions';
import createClientSideCollectionSelector from 'Store/Selectors/createClientSideCollectionSelector';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import getQualities from 'Utilities/Quality/getQualities';
import WorkFileEditorTableContent from './WorkFileEditorTableContent';

function createSchemaSelector() {
  return createSelector(
    (state) => state.settings.qualityProfiles,
    (qualityProfiles) => {
      const qualities = getQualities(qualityProfiles.schema.items);

      let error = null;

      if (qualityProfiles.schemaError) {
        error = 'Unable to load qualities';
      }

      return {
        isFetching: qualityProfiles.isSchemaFetching,
        isPopulated: qualityProfiles.isSchemaPopulated,
        error,
        qualities
      };
    }
  );
}

function createMapStateToProps() {
  return createSelector(
    (state, { workId }) => workId,
    createClientSideCollectionSelector('workFiles'),
    createSchemaSelector(),
    createResearcherSelector(),
    (
      workId,
      workFiles,
      schema,
      researcher
    ) => {
      const {
        items,
        ...otherProps
      } = workFiles;
      return {
        ...schema,
        items,
        ...otherProps,
        isDeleting: workFiles.isDeleting,
        isSaving: workFiles.isSaving
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onSortPress(sortKey) {
      dispatch(setWorkFilesSort({ sortKey }));
    },

    dispatchFetchQualityProfileSchema(name, path) {
      dispatch(fetchQualityProfileSchema());
    },

    dispatchUpdateWorkFiles(updateProps) {
      dispatch(updateWorkFiles(updateProps));
    },

    onDeletePress(workFileIds) {
      dispatch(deleteWorkFiles({ workFileIds }));
    },

    dispatchDeleteWorkFile(id) {
      dispatch(deleteWorkFile(id));
    }
  };
}

class WorkFileEditorTableContentConnector extends Component {

  //
  // Lifecycle

  componentDidMount() {
    this.props.dispatchFetchQualityProfileSchema();
  }

  //
  // Listeners

  onQualityChange = (workFileIds, qualityId) => {
    const quality = {
      quality: _.find(this.props.qualities, { id: qualityId }),
      revision: {
        version: 1,
        real: 0
      }
    };

    this.props.dispatchUpdateWorkFiles({ workFileIds, quality });
  };

  //
  // Render

  render() {
    const {
      dispatchFetchQualityProfileSchema,
      dispatchUpdateWorkFiles,
      ...otherProps
    } = this.props;

    return (
      <WorkFileEditorTableContent
        {...otherProps}
        onQualityChange={this.onQualityChange}
      />
    );
  }
}

WorkFileEditorTableContentConnector.propTypes = {
  researcherId: PropTypes.number.isRequired,
  workId: PropTypes.number,
  qualities: PropTypes.arrayOf(PropTypes.object).isRequired,
  dispatchFetchQualityProfileSchema: PropTypes.func.isRequired,
  dispatchUpdateWorkFiles: PropTypes.func.isRequired,
  dispatchDeleteWorkFile: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, createMapDispatchToProps)(WorkFileEditorTableContentConnector);
