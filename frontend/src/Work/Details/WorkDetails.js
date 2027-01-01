import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { Tab, TabList, TabPanel, Tabs } from 'react-tabs';
import IconButton from 'Components/Link/IconButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarButton from 'Components/Page/Toolbar/PageToolbarButton';
import PageToolbarSection from 'Components/Page/Toolbar/PageToolbarSection';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import SwipeHeaderConnector from 'Components/Swipe/SwipeHeaderConnector';
import { icons } from 'Helpers/Props';
import InteractiveSearchFilterMenuConnector from 'InteractiveSearch/InteractiveSearchFilterMenuConnector';
import InteractiveSearchTable from 'InteractiveSearch/InteractiveSearchTable';
import OrganizePreviewModalConnector from 'Organize/OrganizePreviewModalConnector';
import ResearcherHistoryTable from 'Researcher/History/ResearcherHistoryTable';
import translate from 'Utilities/String/translate';
import CiteWorksModal from 'Work/Citations/CiteWorksModal';
import DeleteWorkModal from 'Work/Delete/DeleteWorkModal';
import EditWorkModalConnector from 'Work/Edit/EditWorkModalConnector';
import ExportWorksModal from 'Work/ExportWorksModal';
import PdfDetailsModal from 'Work/PdfDetails/PdfDetailsModal';
import SendWorksModal from 'Work/Send/SendWorksModal';
import WorkFileEditorTable from 'WorkFile/Editor/WorkFileEditorTable';
import ChooseFigureModal from './ChooseFigureModal';
import WorkDetailsHeaderConnector from './WorkDetailsHeaderConnector';
import WorkVersionsTable from './WorkVersionsTable';
import styles from './WorkDetails.css';

class WorkDetails extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isOrganizeModalOpen: false,
      isEditWorkModalOpen: false,
      isDeleteWorkModalOpen: false,
      isChooseFigureModalOpen: false,
      isExportModalOpen: false,
      isCiteModalOpen: false,
      isPdfDetailsModalOpen: false,
      isZoteroModalOpen: false,
      isPaperlessModalOpen: false,
      selectedTabIndex: 0
    };
  }

  //
  // Listeners

  onOrganizePress = () => {
    this.setState({ isOrganizeModalOpen: true });
  };

  onOrganizeModalClose = () => {
    this.setState({ isOrganizeModalOpen: false });
  };

  onEditWorkPress = () => {
    this.setState({ isEditWorkModalOpen: true });
  };

  onEditWorkModalClose = () => {
    this.setState({ isEditWorkModalOpen: false });
  };

  onDeleteWorkPress = () => {
    this.setState({
      isEditWorkModalOpen: false,
      isDeleteWorkModalOpen: true
    });
  };

  onDeleteWorkModalClose = () => {
    this.setState({ isDeleteWorkModalOpen: false });
  };

  onChooseFigurePress = () => {
    this.setState({ isChooseFigureModalOpen: true });
  };

  onChooseFigureModalClose = () => {
    this.setState({ isChooseFigureModalOpen: false });
  };

  onExportPress = () => {
    this.setState({ isExportModalOpen: true });
  };

  onExportModalClose = () => {
    this.setState({ isExportModalOpen: false });
  };

  onZoteroPress = () => {
    this.setState({ isZoteroModalOpen: true });
  };

  onZoteroModalClose = () => {
    this.setState({ isZoteroModalOpen: false });
  };

  onPaperlessPress = () => {
    this.setState({ isPaperlessModalOpen: true });
  };

  onPaperlessModalClose = () => {
    this.setState({ isPaperlessModalOpen: false });
  };

  onPdfDetailsPress = () => {
    this.setState({ isPdfDetailsModalOpen: true });
  };

  onPdfDetailsModalClose = () => {
    this.setState({ isPdfDetailsModalOpen: false });
  };

  onCitePress = () => {
    this.setState({ isCiteModalOpen: true });
  };

  onCiteModalClose = () => {
    this.setState({ isCiteModalOpen: false });
  };

  onTabSelect = (index, lastIndex) => {
    this.setState({ selectedTabIndex: index });
  };

  //
  // Render

  render() {
    const {
      id,
      title,
      isRefreshing,
      isFetching,
      isPopulated,
      workFilesError,
      hasWorkFiles,
      canChooseFigure,
      versionCount,
      researcher,
      previousWork,
      nextWork,
      isSearching,
      onRefreshPress,
      onSearchPress,
      statistics = {}
    } = this.props;

    const {
      workFileCount = 0
    } = statistics;

    const {
      isOrganizeModalOpen,
      isEditWorkModalOpen,
      isDeleteWorkModalOpen,
      isChooseFigureModalOpen,
      isExportModalOpen,
      isCiteModalOpen,
      isPdfDetailsModalOpen,
      isZoteroModalOpen,
      isPaperlessModalOpen,
      selectedTabIndex
    } = this.state;

    return (
      <PageContent title={title}>
        <PageToolbar>
          <PageToolbarSection>
            <PageToolbarButton
              label={translate('Refresh')}
              iconName={icons.REFRESH}
              spinningName={icons.REFRESH}
              title={translate('RefreshInformation')}
              isSpinning={isRefreshing}
              onPress={onRefreshPress}
            />

            <PageToolbarButton
              label={translate('SearchBook')}
              iconName={icons.SEARCH}
              isSpinning={isSearching}
              onPress={onSearchPress}
            />

            <PageToolbarSeparator />

            <PageToolbarButton
              label={translate('PreviewRename')}
              iconName={icons.ORGANIZE}
              isDisabled={!hasWorkFiles}
              onPress={this.onOrganizePress}
            />

            {
              canChooseFigure &&
                <PageToolbarButton
                  label={translate('ChooseFigure')}
                  iconName={icons.FIGURE}
                  onPress={this.onChooseFigurePress}
                />
            }

            <PageToolbarButton
              label={translate('PdfDetails')}
              iconName={icons.TAGS}
              isDisabled={!hasWorkFiles}
              onPress={this.onPdfDetailsPress}
            />

            <PageToolbarButton
              label={translate('Export')}
              iconName={icons.EXPORT}
              onPress={this.onExportPress}
            />

            <PageToolbarButton
              label={translate('Cite')}
              iconName={icons.QUOTE}
              onPress={this.onCitePress}
            />

            <PageToolbarButton
              label={translate('SendToZotero')}
              iconName={icons.SEND}
              onPress={this.onZoteroPress}
            />

            <PageToolbarButton
              label={translate('SendToPaperless')}
              iconName={icons.SEND_FILE}
              onPress={this.onPaperlessPress}
            />

            <PageToolbarSeparator />

            <PageToolbarButton
              label={translate('Edit')}
              iconName={icons.EDIT}
              onPress={this.onEditWorkPress}
            />

            <PageToolbarButton
              label={translate('Delete')}
              iconName={icons.DELETE}
              onPress={this.onDeleteWorkPress}
            />

          </PageToolbarSection>
        </PageToolbar>

        <PageContentBody innerClassName={styles.innerContentBody}>
          <SwipeHeaderConnector
            className={styles.header}
            nextLink={`/work/${nextWork.titleSlug}`}
            nextComponent={(width) => (
              <WorkDetailsHeaderConnector
                workId={nextWork.id}
                researcher={researcher}
                width={width}
              />
            )}
            prevLink={`/work/${previousWork.titleSlug}`}
            prevComponent={(width) => (
              <WorkDetailsHeaderConnector
                workId={previousWork.id}
                researcher={researcher}
                width={width}
              />
            )}
            currentComponent={(width) => (
              <WorkDetailsHeaderConnector
                workId={id}
                researcher={researcher}
                width={width}
              />
            )}
          >
            <div className={styles.workNavigationButtons}>
              <IconButton
                className={styles.workNavigationButton}
                name={icons.ARROW_LEFT}
                size={30}
                title={translate('GoToInterp', [previousWork.title])}
                to={`/work/${previousWork.titleSlug}`}
              />

              <IconButton
                className={styles.workUpButton}
                name={icons.ARROW_UP}
                size={30}
                title={translate('GoToInterp', [researcher.researcherName])}
                to={`/researcher/${researcher.titleSlug}`}
              />

              <IconButton
                className={styles.workNavigationButton}
                name={icons.ARROW_RIGHT}
                size={30}
                title={translate('GoToInterp', [nextWork.title])}
                to={`/work/${nextWork.titleSlug}`}
              />
            </div>
          </SwipeHeaderConnector>

          <div className={styles.contentContainer}>
            {
              !isPopulated && !workFilesError &&
                <LoadingIndicator />
            }

            {
              !isFetching && workFilesError &&
                <div>
                  {translate('LoadingBookFilesFailed')}
                </div>
            }

            <Tabs selectedIndex={this.state.tabIndex} onSelect={this.onTabSelect}>
              <TabList
                className={styles.tabList}
              >
                <Tab
                  className={styles.tab}
                  selectedClassName={styles.selectedTab}
                >
                  {translate('History')}
                </Tab>

                <Tab
                  className={styles.tab}
                  selectedClassName={styles.selectedTab}
                >
                  {translate('Search')}
                </Tab>

                <Tab
                  className={styles.tab}
                  selectedClassName={styles.selectedTab}
                >
                  {translate('FilesTotal', [workFileCount])}
                </Tab>

                <Tab
                  className={styles.tab}
                  selectedClassName={styles.selectedTab}
                >
                  {translate('VersionsTotal', [versionCount])}
                </Tab>

                {
                  selectedTabIndex === 1 &&
                    <div className={styles.filterIcon}>
                      <InteractiveSearchFilterMenuConnector
                        type="work"
                      />
                    </div>
                }

              </TabList>

              <TabPanel>
                <ResearcherHistoryTable
                  researcherId={researcher.id}
                  workId={id}
                />
              </TabPanel>

              <TabPanel>
                <InteractiveSearchTable
                  workId={id}
                  type="work"
                />
              </TabPanel>

              <TabPanel>
                <WorkFileEditorTable
                  researcherId={researcher.id}
                  workId={id}
                />
              </TabPanel>

              <TabPanel>
                <WorkVersionsTable workId={id} />
              </TabPanel>
            </Tabs>
          </div>

          <OrganizePreviewModalConnector
            isOpen={isOrganizeModalOpen}
            researcherId={researcher.id}
            workId={id}
            onModalClose={this.onOrganizeModalClose}
          />

          <EditWorkModalConnector
            isOpen={isEditWorkModalOpen}
            workId={id}
            researcherId={researcher.id}
            onModalClose={this.onEditWorkModalClose}
            onDeleteResearcherPress={this.onDeleteWorkPress}
          />

          <PdfDetailsModal
            isOpen={isPdfDetailsModalOpen}
            workIds={[id]}
            onModalClose={this.onPdfDetailsModalClose}
          />

          <SendWorksModal
            target="Zotero"
            isOpen={isZoteroModalOpen}
            workIds={[id]}
            onModalClose={this.onZoteroModalClose}
          />

          <SendWorksModal
            target="Paperless"
            isOpen={isPaperlessModalOpen}
            workIds={[id]}
            onModalClose={this.onPaperlessModalClose}
          />

          <CiteWorksModal
            isOpen={isCiteModalOpen}
            workIds={[id]}
            onModalClose={this.onCiteModalClose}
          />

          <ExportWorksModal
            isOpen={isExportModalOpen}
            workIds={[id]}
            onModalClose={this.onExportModalClose}
          />

          <ChooseFigureModal
            isOpen={isChooseFigureModalOpen}
            workId={id}
            onModalClose={this.onChooseFigureModalClose}
          />

          <DeleteWorkModal
            isOpen={isDeleteWorkModalOpen}
            workId={id}
            researcherSlug={researcher.titleSlug}
            onModalClose={this.onDeleteWorkModalClose}
          />

        </PageContentBody>
      </PageContent>
    );
  }
}

WorkDetails.propTypes = {
  id: PropTypes.number.isRequired,
  titleSlug: PropTypes.string.isRequired,
  title: PropTypes.string.isRequired,
  collectionTitle: PropTypes.string.isRequired,
  pageCount: PropTypes.number,
  overview: PropTypes.string,
  releaseDate: PropTypes.string.isRequired,
  images: PropTypes.arrayOf(PropTypes.object).isRequired,
  links: PropTypes.arrayOf(PropTypes.object).isRequired,
  statistics: PropTypes.object.isRequired,
  monitored: PropTypes.bool.isRequired,
  shortDateFormat: PropTypes.string.isRequired,
  isSaving: PropTypes.bool.isRequired,
  isRefreshing: PropTypes.bool,
  isSearching: PropTypes.bool,
  isFetching: PropTypes.bool,
  isPopulated: PropTypes.bool,
  workFilesError: PropTypes.object,
  hasWorkFiles: PropTypes.bool.isRequired,
  canChooseFigure: PropTypes.bool,
  versionCount: PropTypes.number.isRequired,
  researcher: PropTypes.object,
  previousWork: PropTypes.object,
  nextWork: PropTypes.object,
  isSmallScreen: PropTypes.bool.isRequired,
  onMonitorTogglePress: PropTypes.func.isRequired,
  onRefreshPress: PropTypes.func,
  onSearchPress: PropTypes.func.isRequired
};

WorkDetails.defaultProps = {
  isSaving: false
};

export default WorkDetails;
