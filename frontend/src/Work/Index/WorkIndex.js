import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageJumpBar from 'Components/Page/PageJumpBar';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarButton from 'Components/Page/Toolbar/PageToolbarButton';
import PageToolbarSection from 'Components/Page/Toolbar/PageToolbarSection';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import TableOptionsModalWrapper from 'Components/Table/TableOptions/TableOptionsModalWrapper';
import { align, icons, kinds, sortDirections } from 'Helpers/Props';
import NoResearcher from 'Researcher/NoResearcher';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import hasDifferentItemsOrOrder from 'Utilities/Object/hasDifferentItemsOrOrder';
import translate from 'Utilities/String/translate';
import getSelectedIds from 'Utilities/Table/getSelectedIds';
import selectAll from 'Utilities/Table/selectAll';
import toggleSelected from 'Utilities/Table/toggleSelected';
import CiteWorksModal from 'Work/Citations/CiteWorksModal';
import WorkEditorFooterConnector from 'Work/Editor/WorkEditorFooterConnector';
import ExportWorksModal from 'Work/ExportWorksModal';
import PdfDetailsModal from 'Work/PdfDetails/PdfDetailsModal';
import SendWorksModal from 'Work/Send/SendWorksModal';
import WorkIndexFilterMenu from './Menus/WorkIndexFilterMenu';
import WorkIndexSortMenu from './Menus/WorkIndexSortMenu';
import WorkIndexViewMenu from './Menus/WorkIndexViewMenu';
import WorkIndexOverviewOptionsModal from './Overview/Options/WorkIndexOverviewOptionsModal';
import WorkIndexOverviewsConnector from './Overview/WorkIndexOverviewsConnector';
import WorkIndexPosterOptionsModal from './Posters/Options/WorkIndexPosterOptionsModal';
import WorkIndexPostersConnector from './Posters/WorkIndexPostersConnector';
import WorkIndexTableConnector from './Table/WorkIndexTableConnector';
import WorkIndexTableOptionsConnector from './Table/WorkIndexTableOptionsConnector';
import WorkIndexFooterConnector from './WorkIndexFooterConnector';
import styles from './WorkIndex.css';

function getViewComponent(view) {
  if (view === 'posters') {
    return WorkIndexPostersConnector;
  }

  if (view === 'overview') {
    return WorkIndexOverviewsConnector;
  }

  return WorkIndexTableConnector;
}

class WorkIndex extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      scroller: null,
      jumpBarItems: { order: [] },
      jumpToCharacter: null,
      isPosterOptionsModalOpen: false,
      isOverviewOptionsModalOpen: false,
      isConfirmSearchModalOpen: false,
      isEditorActive: false,
      isExportModalOpen: false,
      isCiteModalOpen: false,
      isPdfDetailsModalOpen: false,
      isZoteroModalOpen: false,
      isPaperlessModalOpen: false,
      allSelected: false,
      allUnselected: false,
      lastToggled: null,
      selectedState: {}
    };
  }

  componentDidMount() {
    this.setJumpBarItems();
    this.setSelectedState();
  }

  componentDidUpdate(prevProps) {
    const {
      items,
      sortKey,
      sortDirection
    } = this.props;

    if (sortKey !== prevProps.sortKey ||
        sortDirection !== prevProps.sortDirection ||
        hasDifferentItemsOrOrder(prevProps.items, items)
    ) {
      this.setJumpBarItems();
      this.setSelectedState();
    }

    if (this.state.jumpToCharacter != null) {
      this.setState({ jumpToCharacter: null });
    }
  }

  //
  // Control

  setScrollerRef = (ref) => {
    this.setState({ scroller: ref });
  };

  getSelectedIds = () => {
    if (this.state.allUnselected) {
      return [];
    }
    return getSelectedIds(this.state.selectedState);
  };

  setSelectedState() {
    const {
      items
    } = this.props;

    const {
      selectedState
    } = this.state;

    const newSelectedState = {};

    items.forEach((work) => {
      const isItemSelected = selectedState[work.id];

      if (isItemSelected) {
        newSelectedState[work.id] = isItemSelected;
      } else {
        newSelectedState[work.id] = false;
      }
    });

    const selectedCount = getSelectedIds(newSelectedState).length;
    const newStateCount = Object.keys(newSelectedState).length;
    let isAllSelected = false;
    let isAllUnselected = false;

    if (selectedCount === 0) {
      isAllUnselected = true;
    } else if (selectedCount === newStateCount) {
      isAllSelected = true;
    }

    this.setState({ selectedState: newSelectedState, allSelected: isAllSelected, allUnselected: isAllUnselected });
  }

  setJumpBarItems() {
    const {
      items,
      sortKey,
      sortDirection,
      isPopulated
    } = this.props;

    // Reset if not sorting by sortName
    if (!isPopulated || (sortKey !== 'title' && sortKey !== 'researcherTitle')) {
      this.setState({ jumpBarItems: { order: [] } });
      return;
    }

    const characters = _.reduce(items, (acc, item) => {
      let char = item[sortKey].charAt(0);

      if (!isNaN(char)) {
        char = '#';
      }

      if (char in acc) {
        acc[char] = acc[char] + 1;
      } else {
        acc[char] = 1;
      }

      return acc;
    }, {});

    const order = Object.keys(characters).sort();

    // Reverse if sorting descending
    if (sortDirection === sortDirections.DESCENDING) {
      order.reverse();
    }

    const jumpBarItems = {
      characters,
      order
    };

    this.setState({ jumpBarItems });
  }

  //
  // Listeners

  onPosterOptionsPress = () => {
    this.setState({ isPosterOptionsModalOpen: true });
  };

  onPosterOptionsModalClose = () => {
    this.setState({ isPosterOptionsModalOpen: false });
  };

  onOverviewOptionsPress = () => {
    this.setState({ isOverviewOptionsModalOpen: true });
  };

  onOverviewOptionsModalClose = () => {
    this.setState({ isOverviewOptionsModalOpen: false });
  };

  onEditorTogglePress = () => {
    if (this.state.isEditorActive) {
      this.setState({ isEditorActive: false });
    } else {
      const newState = selectAll(this.state.selectedState, false);
      newState.isEditorActive = true;
      this.setState(newState);
    }
  };

  onJumpBarItemPress = (jumpToCharacter) => {
    this.setState({ jumpToCharacter });
  };

  onSelectAllChange = ({ value }) => {
    this.setState(selectAll(this.state.selectedState, value));
  };

  onSelectAllPress = () => {
    this.onSelectAllChange({ value: !this.state.allSelected });
  };

  onSelectedChange = ({ id, value, shiftKey = false }) => {
    this.setState((state) => {
      return toggleSelected(state, this.props.items, id, value, shiftKey);
    });
  };

  onSaveSelected = (changes) => {
    this.props.onSaveSelected({
      workIds: this.getSelectedIds(),
      ...changes
    });
  };

  onSearchPress = () => {
    this.setState({ isConfirmSearchModalOpen: true });
  };

  onRefreshWorkPress = () => {
    const selectedIds = this.getSelectedIds();
    const refreshIds = this.state.isEditorActive && selectedIds.length > 0 ? selectedIds : [];

    this.props.onRefreshWorkPress(refreshIds);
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

  onSearchConfirmed = () => {
    const selectedWorkIds = this.getSelectedIds();
    const searchIds = this.state.isEditorActive && selectedWorkIds.length > 0 ? selectedWorkIds : this.props.items.map((m) => m.id);

    this.props.onSearchPress(searchIds);
    this.setState({ isConfirmSearchModalOpen: false });
  };

  onConfirmSearchModalClose = () => {
    this.setState({ isConfirmSearchModalOpen: false });
  };

  //
  // Render

  render() {
    const {
      isFetching,
      isPopulated,
      error,
      totalItems,
      items,
      columns,
      selectedFilterKey,
      filters,
      customFilters,
      sortKey,
      sortDirection,
      view,
      isRefreshingWork,
      isRssSyncExecuting,
      isSearching,
      isSaving,
      saveError,
      isDeleting,
      deleteError,
      onScroll,
      onSortSelect,
      onFilterSelect,
      onViewSelect,
      onRssSyncPress,
      ...otherProps
    } = this.props;

    const {
      scroller,
      jumpBarItems,
      jumpToCharacter,
      isPosterOptionsModalOpen,
      isOverviewOptionsModalOpen,
      isConfirmSearchModalOpen,
      isEditorActive,
      isExportModalOpen,
      isCiteModalOpen,
      isPdfDetailsModalOpen,
      isZoteroModalOpen,
      isPaperlessModalOpen,
      selectedState,
      allSelected,
      allUnselected
    } = this.state;

    const selectedWorkIds = this.getSelectedIds();

    const ViewComponent = getViewComponent(view);
    const isLoaded = !!(!error && isPopulated && items.length && scroller);
    const hasNoResearcher = !totalItems;

    const refreshLabel = isEditorActive && selectedWorkIds.length > 0 ? translate('UpdateSelected') : translate('UpdateAll');
    const searchIndexLabel = selectedFilterKey === 'all' ? translate('SearchAll') : translate('SearchFiltered');
    const searchEditorLabel = selectedWorkIds.length > 0 ? translate('SearchSelected') : translate('SearchAll');
    const exportIds = isEditorActive && selectedWorkIds.length > 0 ? selectedWorkIds : items.map((m) => m.id);
    const exportLabel = isEditorActive && selectedWorkIds.length > 0 ? translate('ExportSelected') : translate('Export');
    const searchWarningCount = isEditorActive && selectedWorkIds.length > 0 ? selectedWorkIds.length : items.length;

    return (
      <PageContent>
        <PageToolbar>
          <PageToolbarSection>
            <PageToolbarButton
              label={refreshLabel}
              iconName={icons.REFRESH}
              spinningName={icons.REFRESH}
              isSpinning={isRefreshingWork}
              onPress={this.onRefreshWorkPress}
            />

            <PageToolbarButton
              label={translate('RSSSync')}
              iconName={icons.RSS}
              isSpinning={isRssSyncExecuting}
              isDisabled={hasNoResearcher}
              onPress={onRssSyncPress}
            />

            <PageToolbarSeparator />

            <PageToolbarButton
              label={isEditorActive ? searchEditorLabel : searchIndexLabel}
              iconName={icons.SEARCH}
              isDisabled={isSearching || !items.length}
              onPress={this.onSearchPress}
            />

            <PageToolbarButton
              label={exportLabel}
              iconName={icons.EXPORT}
              isDisabled={!items.length}
              onPress={this.onExportPress}
            />

            {
              isEditorActive &&
                <PageToolbarButton
                  label={translate('CiteSelected')}
                  iconName={icons.QUOTE}
                  isDisabled={!selectedWorkIds.length}
                  onPress={this.onCitePress}
                />
            }

            {
              isEditorActive &&
                <PageToolbarButton
                  label={translate('SendToZotero')}
                  iconName={icons.SEND}
                  isDisabled={!selectedWorkIds.length}
                  onPress={this.onZoteroPress}
                />
            }

            {
              isEditorActive &&
                <PageToolbarButton
                  label={translate('SendToPaperless')}
                  iconName={icons.SEND_FILE}
                  isDisabled={!selectedWorkIds.length}
                  onPress={this.onPaperlessPress}
                />
            }

            {
              isEditorActive &&
                <PageToolbarButton
                  label={translate('PdfDetails')}
                  iconName={icons.TAGS}
                  isDisabled={!selectedWorkIds.length}
                  onPress={this.onPdfDetailsPress}
                />
            }

            <PageToolbarSeparator />

            {
              isEditorActive ?
                <PageToolbarButton
                  label={translate('BookIndex')}
                  iconName={icons.RESEARCHER_CONTINUING}
                  isDisabled={hasNoResearcher}
                  onPress={this.onEditorTogglePress}
                /> :
                <PageToolbarButton
                  label={translate('BookEditor')}
                  iconName={icons.EDIT}
                  isDisabled={hasNoResearcher}
                  onPress={this.onEditorTogglePress}
                />
            }

            {
              isEditorActive ?
                <PageToolbarButton
                  label={allSelected ? translate('UnselectAll') : translate('SelectAll')}
                  iconName={icons.CHECK_SQUARE}
                  isDisabled={hasNoResearcher}
                  onPress={this.onSelectAllPress}
                /> :
                null
            }

          </PageToolbarSection>

          <PageToolbarSection
            alignContent={align.RIGHT}
            collapseButtons={false}
          >
            {
              view === 'table' ?
                <TableOptionsModalWrapper
                  {...otherProps}
                  columns={columns}
                  optionsComponent={WorkIndexTableOptionsConnector}
                >
                  <PageToolbarButton
                    label={translate('Options')}
                    iconName={icons.TABLE}
                  />
                </TableOptionsModalWrapper> :
                null
            }

            {
              view === 'posters' ?
                <PageToolbarButton
                  label={translate('Options')}
                  iconName={icons.POSTER}
                  isDisabled={hasNoResearcher}
                  onPress={this.onPosterOptionsPress}
                /> :
                null
            }

            {
              view === 'overview' ?
                <PageToolbarButton
                  label={translate('Options')}
                  iconName={icons.OVERVIEW}
                  isDisabled={hasNoResearcher}
                  onPress={this.onOverviewOptionsPress}
                /> :
                null
            }

            <PageToolbarSeparator />

            <WorkIndexViewMenu
              view={view}
              isDisabled={hasNoResearcher}
              onViewSelect={onViewSelect}
            />

            <WorkIndexSortMenu
              sortKey={sortKey}
              sortDirection={sortDirection}
              isDisabled={hasNoResearcher}
              onSortSelect={onSortSelect}
            />

            <WorkIndexFilterMenu
              selectedFilterKey={selectedFilterKey}
              filters={filters}
              customFilters={customFilters}
              isDisabled={hasNoResearcher}
              onFilterSelect={onFilterSelect}
            />
          </PageToolbarSection>
        </PageToolbar>

        <div className={styles.pageContentBodyWrapper}>
          <PageContentBody
            registerScroller={this.setScrollerRef}
            className={styles.contentBody}
            innerClassName={styles[`${view}InnerContentBody`]}
            onScroll={onScroll}
          >
            {
              isFetching && !isPopulated &&
                <LoadingIndicator />
            }

            {
              !isFetching && !!error &&
                <div className={styles.errorMessage}>
                  {getErrorMessage(error, translate('FailedToLoadWorksFromApi'))}
                </div>
            }

            {
              isLoaded &&
                <div className={styles.contentBodyContainer}>
                  <ViewComponent
                    scroller={scroller}
                    items={items}
                    filters={filters}
                    sortKey={sortKey}
                    sortDirection={sortDirection}
                    jumpToCharacter={jumpToCharacter}
                    isEditorActive={isEditorActive}
                    allSelected={allSelected}
                    allUnselected={allUnselected}
                    onSelectedChange={this.onSelectedChange}
                    onSelectAllChange={this.onSelectAllChange}
                    selectedState={selectedState}
                    {...otherProps}
                  />

                  <WorkIndexFooterConnector />
                </div>
            }

            {
              !error && isPopulated && !items.length &&
                <NoResearcher
                  totalItems={totalItems}
                  itemType={'works'}
                />
            }
          </PageContentBody>

          {
            isLoaded && !!jumpBarItems.order.length &&
              <PageJumpBar
                items={jumpBarItems}
                onItemPress={this.onJumpBarItemPress}
              />
          }
        </div>

        {
          isLoaded && isEditorActive &&
            <WorkEditorFooterConnector
              workIds={selectedWorkIds}
              selectedCount={selectedWorkIds.length}
              isSaving={isSaving}
              saveError={saveError}
              isDeleting={isDeleting}
              deleteError={deleteError}
              onSaveSelected={this.onSaveSelected}
            />
        }

        <PdfDetailsModal
          isOpen={isPdfDetailsModalOpen}
          workIds={selectedWorkIds}
          onModalClose={this.onPdfDetailsModalClose}
        />

        <SendWorksModal
          target="Zotero"
          isOpen={isZoteroModalOpen}
          workIds={selectedWorkIds}
          onModalClose={this.onZoteroModalClose}
        />

        <SendWorksModal
          target="Paperless"
          isOpen={isPaperlessModalOpen}
          workIds={selectedWorkIds}
          onModalClose={this.onPaperlessModalClose}
        />

        <CiteWorksModal
          isOpen={isCiteModalOpen}
          workIds={selectedWorkIds}
          onModalClose={this.onCiteModalClose}
        />

        <ExportWorksModal
          isOpen={isExportModalOpen}
          workIds={exportIds}
          onModalClose={this.onExportModalClose}
        />

        <WorkIndexPosterOptionsModal
          isOpen={isPosterOptionsModalOpen}
          onModalClose={this.onPosterOptionsModalClose}
        />

        <WorkIndexOverviewOptionsModal
          isOpen={isOverviewOptionsModalOpen}
          onModalClose={this.onOverviewOptionsModalClose}

        />

        <ConfirmModal
          isOpen={isConfirmSearchModalOpen}
          kind={kinds.DANGER}
          title={translate('MassBookSearch')}
          message={
            <div>
              <div>
                {translate('MassBookSearchWarning', [searchWarningCount])}
              </div>
              <div>
                {translate('ThisCannotBeCancelled')}
              </div>
            </div>
          }
          confirmLabel={translate('Search')}
          onConfirm={this.onSearchConfirmed}
          onCancel={this.onConfirmSearchModalClose}
        />
      </PageContent>
    );
  }
}

WorkIndex.propTypes = {
  isFetching: PropTypes.bool.isRequired,
  isPopulated: PropTypes.bool.isRequired,
  error: PropTypes.object,
  totalItems: PropTypes.number.isRequired,
  items: PropTypes.arrayOf(PropTypes.object).isRequired,
  columns: PropTypes.arrayOf(PropTypes.object).isRequired,
  selectedFilterKey: PropTypes.oneOfType([PropTypes.string, PropTypes.number]).isRequired,
  filters: PropTypes.arrayOf(PropTypes.object).isRequired,
  customFilters: PropTypes.arrayOf(PropTypes.object).isRequired,
  sortKey: PropTypes.string,
  sortDirection: PropTypes.oneOf(sortDirections.all),
  view: PropTypes.string.isRequired,
  isRefreshingWork: PropTypes.bool.isRequired,
  isSearching: PropTypes.bool.isRequired,
  isRssSyncExecuting: PropTypes.bool.isRequired,
  isSmallScreen: PropTypes.bool.isRequired,
  isSaving: PropTypes.bool.isRequired,
  saveError: PropTypes.object,
  isDeleting: PropTypes.bool.isRequired,
  deleteError: PropTypes.object,
  onSortSelect: PropTypes.func.isRequired,
  onFilterSelect: PropTypes.func.isRequired,
  onViewSelect: PropTypes.func.isRequired,
  onRefreshWorkPress: PropTypes.func.isRequired,
  onRssSyncPress: PropTypes.func.isRequired,
  onSearchPress: PropTypes.func.isRequired,
  onScroll: PropTypes.func.isRequired,
  onSaveSelected: PropTypes.func.isRequired
};

export default WorkIndex;
