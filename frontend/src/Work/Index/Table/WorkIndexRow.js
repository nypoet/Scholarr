import classNames from 'classnames';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import RelativeDateCellConnector from 'Components/Table/Cells/RelativeDateCellConnector';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import VirtualTableSelectCell from 'Components/Table/Cells/VirtualTableSelectCell';
import TagListConnector from 'Components/TagListConnector';
import { icons } from 'Helpers/Props';
import DeleteResearcherModal from 'Researcher/Delete/DeleteResearcherModal';
import EditResearcherModalConnector from 'Researcher/Edit/EditResearcherModalConnector';
import ResearcherNameLink from 'Researcher/ResearcherNameLink';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import EditWorkModalConnector from 'Work/Edit/EditWorkModalConnector';
import { paperFieldNames } from 'Work/paperFieldColumns';
import PaperFieldValue from 'Work/PaperFieldValue';
import RetractedMarker from 'Work/RetractedMarker';
import WorkNameLink from 'Work/WorkNameLink';
import WorkStatusCell from './WorkStatusCell';
import styles from './WorkIndexRow.css';

class WorkIndexRow extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      hasBannerError: false,
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: false,
      isEditWorkModalOpen: false
    };
  }

  onEditResearcherPress = () => {
    this.setState({ isEditResearcherModalOpen: true });
  };

  onEditResearcherModalClose = () => {
    this.setState({ isEditResearcherModalOpen: false });
  };

  onDeleteResearcherPress = () => {
    this.setState({
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: true
    });
  };

  onDeleteResearcherModalClose = () => {
    this.setState({ isDeleteResearcherModalOpen: false });
  };

  onEditWorkPress = () => {
    this.setState({ isEditWorkModalOpen: true });
  };

  onEditWorkModalClose = () => {
    this.setState({ isEditWorkModalOpen: false });
  };

  onUseSceneNumberingChange = () => {
    // Mock handler to satisfy `onChange` being required for `CheckInput`.
    //
  };

  onBannerLoad = () => {
    if (this.state.hasBannerError) {
      this.setState({ hasBannerError: false });
    }
  };

  onBannerLoadError = () => {
    if (!this.state.hasBannerError) {
      this.setState({ hasBannerError: true });
    }
  };

  //
  // Render

  render() {
    const {
      id,
      researcherId,
      monitored,
      title,
      researcher,
      titleSlug,
      qualityProfile,
      releaseDate,
      added,
      statistics,
      genres,
      isRetracted,
      tags,
      showSearchAction,
      columns,
      isRefreshingWork,
      isSearchingWork,
      isEditorActive,
      isSelected,
      onRefreshWorkPress,
      onSearchPress,
      onSelectedChange
    } = this.props;

    const {
      workFileCount,
      sizeOnDisk
    } = statistics;

    const {
      isEditResearcherModalOpen,
      isDeleteResearcherModalOpen,
      isEditWorkModalOpen
    } = this.state;

    return (
      <>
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
                <VirtualTableSelectCell
                  inputClassName={styles.checkInput}
                  id={id}
                  key={name}
                  isSelected={isSelected}
                  isDisabled={false}
                  onSelectedChange={onSelectedChange}
                />
              );
            }

            if (name === 'status') {
              return (
                <WorkStatusCell
                  key={name}
                  className={styles[name]}
                  monitored={monitored}
                  status={status}
                  component={VirtualTableRowCell}
                />
              );
            }

            if (name === 'title') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={classNames(
                    styles[name]
                  )}
                >
                  <RetractedMarker isRetracted={isRetracted} />

                  <WorkNameLink
                    titleSlug={titleSlug}
                    title={title}
                  />
                </VirtualTableRowCell>
              );
            }

            if (name === 'researcherName') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={classNames(
                    styles[name]
                  )}
                >
                  <ResearcherNameLink
                    titleSlug={researcher.titleSlug}
                    researcherName={researcher.researcherName}
                  />
                </VirtualTableRowCell>
              );
            }

            if (name === 'qualityProfileId') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  {qualityProfile?.name ?? ''}
                </VirtualTableRowCell>
              );
            }

            if (name === 'releaseDate') {
              return (
                <RelativeDateCellConnector
                  key={name}
                  className={styles[name]}
                  date={releaseDate}
                  component={VirtualTableRowCell}
                />
              );
            }

            if (name === 'added') {
              return (
                <RelativeDateCellConnector
                  key={name}
                  className={styles[name]}
                  date={added}
                  component={VirtualTableRowCell}
                />
              );
            }

            if (name === 'workFileCount') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  {workFileCount}
                </VirtualTableRowCell>
              );
            }

            if (name === 'path') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  {researcher.path}
                </VirtualTableRowCell>
              );
            }

            if (name === 'sizeOnDisk') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  {formatBytes(sizeOnDisk)}
                </VirtualTableRowCell>
              );
            }

            if (name === 'genres') {
              const joinedGenres = genres.join(', ');

              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  <span title={joinedGenres}>
                    {joinedGenres}
                  </span>
                </VirtualTableRowCell>
              );
            }

            if (paperFieldNames.includes(name)) {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  <PaperFieldValue
                    name={name}
                    work={this.props}
                  />
                </VirtualTableRowCell>
              );
            }

            if (name === 'tags') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  <TagListConnector
                    tags={tags}
                  />
                </VirtualTableRowCell>
              );
            }

            if (name === 'actions') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  <SpinnerIconButton
                    name={icons.REFRESH}
                    title={translate('RefreshBook')}
                    isSpinning={isRefreshingWork}
                    onPress={onRefreshWorkPress}
                  />

                  {
                    showSearchAction &&
                      <SpinnerIconButton
                        className={styles.action}
                        name={icons.SEARCH}
                        title={translate('SearchForMonitoredBooks')}
                        isSpinning={isSearchingWork}
                        onPress={onSearchPress}
                      />
                  }

                  <IconButton
                    name={icons.INTERACTIVE}
                    title={translate('EditAuthor')}
                    onPress={this.onEditResearcherPress}
                  />

                  <IconButton
                    className={styles.action}
                    name={icons.EDIT}
                    title={translate('EditBook')}
                    onPress={this.onEditWorkPress}
                  />
                </VirtualTableRowCell>
              );
            }

            return null;
          })
        }

        <EditResearcherModalConnector
          isOpen={isEditResearcherModalOpen}
          researcherId={researcherId}
          onModalClose={this.onEditResearcherModalClose}
          onDeleteResearcherPress={this.onDeleteResearcherPress}
        />

        <DeleteResearcherModal
          isOpen={isDeleteResearcherModalOpen}
          researcherId={researcherId}
          onModalClose={this.onDeleteResearcherModalClose}
        />

        <EditWorkModalConnector
          isOpen={isEditWorkModalOpen}
          researcherId={researcherId}
          workId={id}
          onModalClose={this.onEditWorkModalClose}
        />
      </>
    );
  }
}

WorkIndexRow.propTypes = {
  id: PropTypes.number.isRequired,
  researcherId: PropTypes.number.isRequired,
  monitored: PropTypes.bool.isRequired,
  title: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  researcher: PropTypes.object.isRequired,
  qualityProfile: PropTypes.object.isRequired,
  releaseDate: PropTypes.string,
  added: PropTypes.string,
  statistics: PropTypes.object.isRequired,
  genres: PropTypes.arrayOf(PropTypes.string).isRequired,
  isRetracted: PropTypes.bool,
  tags: PropTypes.arrayOf(PropTypes.number).isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  showSearchAction: PropTypes.bool.isRequired,
  columns: PropTypes.arrayOf(PropTypes.object).isRequired,
  isRefreshingWork: PropTypes.bool.isRequired,
  isSearchingWork: PropTypes.bool.isRequired,
  onRefreshWorkPress: PropTypes.func.isRequired,
  onSearchPress: PropTypes.func.isRequired,
  isEditorActive: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool,
  onSelectedChange: PropTypes.func.isRequired
};

WorkIndexRow.defaultProps = {
  statistics: {
    workCount: 0,
    workFileCount: 0,
    totalWorkCount: 0
  },
  genres: [],
  tags: []
};

export default WorkIndexRow;
