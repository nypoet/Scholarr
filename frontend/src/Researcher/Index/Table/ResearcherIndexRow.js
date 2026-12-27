import classNames from 'classnames';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import ProgressBar from 'Components/ProgressBar';
import RelativeDateCellConnector from 'Components/Table/Cells/RelativeDateCellConnector';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import VirtualTableSelectCell from 'Components/Table/Cells/VirtualTableSelectCell';
import TagListConnector from 'Components/TagListConnector';
import { icons } from 'Helpers/Props';
import DeleteResearcherModal from 'Researcher/Delete/DeleteResearcherModal';
import EditResearcherModalConnector from 'Researcher/Edit/EditResearcherModalConnector';
import ResearcherBanner from 'Researcher/ResearcherBanner';
import ResearcherNameLink from 'Researcher/ResearcherNameLink';
import formatBytes from 'Utilities/Number/formatBytes';
import getProgressBarKind from 'Utilities/Researcher/getProgressBarKind';
import translate from 'Utilities/String/translate';
import WorkTitleLink from 'Work/WorkTitleLink';
import hasGrowableColumns from './hasGrowableColumns';
import ResearcherStatusCell from './ResearcherStatusCell';
import styles from './ResearcherIndexRow.css';

class ResearcherIndexRow extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      hasBannerError: false,
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: false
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
      monitored,
      status,
      researcherName,
      researcherNameLastFirst,
      titleSlug,
      qualityProfile,
      metadataProfile,
      nextWork,
      lastWork,
      added,
      statistics = {},
      genres,
      disambiguation,
      path,
      tags,
      images,
      showBanners,
      showTitle,
      showSearchAction,
      columns,
      isRefreshingResearcher,
      isSearchingResearcher,
      isEditorActive,
      isSelected,
      onRefreshResearcherPress,
      onSearchPress,
      onSelectedChange
    } = this.props;

    const {
      workCount = 0,
      availableWorkCount = 0,
      workFileCount = 0,
      totalWorkCount = 0,
      sizeOnDisk = 0
    } = statistics;

    const {
      hasBannerError,
      isEditResearcherModalOpen,
      isDeleteResearcherModalOpen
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
                <ResearcherStatusCell
                  key={name}
                  className={styles[name]}
                  monitored={monitored}
                  status={status}
                  component={VirtualTableRowCell}
                />
              );
            }

            if (name === 'sortName') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={classNames(
                    styles[name],
                    showBanners && styles.banner,
                    showBanners && !hasGrowableColumns(columns) && styles.bannerGrow
                  )}
                >
                  {
                    showBanners ?
                      <Link
                        className={styles.link}
                        to={`/researcher/${titleSlug}`}
                      >
                        <ResearcherBanner
                          className={styles.bannerImage}
                          images={images}
                          lazy={false}
                          overflow={true}
                          onError={this.onBannerLoadError}
                          onLoad={this.onBannerLoad}
                        />

                        {
                          hasBannerError &&
                            <div className={styles.overlayTitle}>
                              {showTitle === 'firstLast' ? researcherName : researcherNameLastFirst}
                            </div>
                        }
                      </Link> :

                      <ResearcherNameLink
                        titleSlug={titleSlug}
                        researcherName={showTitle === 'firstLast' ? researcherName : researcherNameLastFirst}
                      />
                  }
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

            if (name === 'metadataProfileId') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  {metadataProfile?.name ?? ''}
                </VirtualTableRowCell>
              );
            }

            if (name === 'nextWork') {
              if (nextWork) {
                return (
                  <VirtualTableRowCell
                    key={name}
                    className={styles[name]}
                  >
                    <WorkTitleLink
                      title={nextWork.title}
                      disambiguation={nextWork.disambiguation}
                      titleSlug={nextWork.titleSlug}
                    />
                  </VirtualTableRowCell>
                );
              }
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  None
                </VirtualTableRowCell>
              );
            }

            if (name === 'lastWork') {
              if (lastWork) {
                return (
                  <VirtualTableRowCell
                    key={name}
                    className={styles[name]}
                  >
                    <WorkTitleLink
                      title={lastWork.title}
                      disambiguation={lastWork.disambiguation}
                      titleSlug={lastWork.titleSlug}
                    />
                  </VirtualTableRowCell>
                );
              }
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  None
                </VirtualTableRowCell>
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

            if (name === 'workProgress') {
              const progress = workCount ? (availableWorkCount / workCount) * 100 : 100;

              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  <ProgressBar
                    progress={progress}
                    kind={getProgressBarKind(status, monitored, progress)}
                    showText={true}
                    text={`${availableWorkCount} / ${workCount}`}
                    title={translate('AuthorProgressBarText', { workCount, availableWorkCount, workFileCount, totalWorkCount })}
                    width={125}
                  />
                </VirtualTableRowCell>
              );
            }

            if (name === 'citationCount' || name === 'hIndex' || name === 'i10Index') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  {this.props[name]?.toLocaleString()}
                </VirtualTableRowCell>
              );
            }

            if (name === 'disambiguation') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  <span title={disambiguation}>
                    {disambiguation}
                  </span>
                </VirtualTableRowCell>
              );
            }

            if (name === 'path') {
              return (
                <VirtualTableRowCell
                  key={name}
                  className={styles[name]}
                >
                  {path}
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
                    title={translate('RefreshAuthor')}
                    isSpinning={isRefreshingResearcher}
                    onPress={onRefreshResearcherPress}
                  />

                  {
                    showSearchAction &&
                      <SpinnerIconButton
                        className={styles.action}
                        name={icons.SEARCH}
                        title={translate('SearchForMonitoredBooks')}
                        isSpinning={isSearchingResearcher}
                        onPress={onSearchPress}
                      />
                  }

                  <IconButton
                    name={icons.EDIT}
                    title={translate('EditAuthor')}
                    onPress={this.onEditResearcherPress}
                  />
                </VirtualTableRowCell>
              );
            }

            return null;
          })
        }

        <EditResearcherModalConnector
          isOpen={isEditResearcherModalOpen}
          researcherId={id}
          onModalClose={this.onEditResearcherModalClose}
          onDeleteResearcherPress={this.onDeleteResearcherPress}
        />

        <DeleteResearcherModal
          isOpen={isDeleteResearcherModalOpen}
          researcherId={id}
          onModalClose={this.onDeleteResearcherModalClose}
        />
      </>
    );
  }
}

ResearcherIndexRow.propTypes = {
  id: PropTypes.number.isRequired,
  monitored: PropTypes.bool.isRequired,
  status: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired,
  researcherNameLastFirst: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  qualityProfile: PropTypes.object.isRequired,
  metadataProfile: PropTypes.object.isRequired,
  nextWork: PropTypes.object,
  lastWork: PropTypes.object,
  added: PropTypes.string,
  statistics: PropTypes.object.isRequired,
  latestWork: PropTypes.object,
  citationCount: PropTypes.number,
  hIndex: PropTypes.number,
  i10Index: PropTypes.number,
  disambiguation: PropTypes.string,
  path: PropTypes.string.isRequired,
  genres: PropTypes.arrayOf(PropTypes.string).isRequired,
  tags: PropTypes.arrayOf(PropTypes.number).isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  showBanners: PropTypes.bool.isRequired,
  showTitle: PropTypes.string.isRequired,
  showSearchAction: PropTypes.bool.isRequired,
  columns: PropTypes.arrayOf(PropTypes.object).isRequired,
  isRefreshingResearcher: PropTypes.bool.isRequired,
  isSearchingResearcher: PropTypes.bool.isRequired,
  onRefreshResearcherPress: PropTypes.func.isRequired,
  onSearchPress: PropTypes.func.isRequired,
  isEditorActive: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool,
  onSelectedChange: PropTypes.func.isRequired
};

ResearcherIndexRow.defaultProps = {
  statistics: {
    workCount: 0,
    workFileCount: 0,
    totalWorkCount: 0
  },
  genres: [],
  tags: []
};

export default ResearcherIndexRow;
