import PropTypes from 'prop-types';
import React, { Component } from 'react';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import { icons } from 'Helpers/Props';
import DeleteResearcherModal from 'Researcher/Delete/DeleteResearcherModal';
import EditResearcherModalConnector from 'Researcher/Edit/EditResearcherModalConnector';
import translate from 'Utilities/String/translate';

class ResearcherIndexActionsCell extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      isEditResearcherModalOpen: false,
      isDeleteResearcherModalOpen: false
    };
  }

  //
  // Listeners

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

  //
  // Render

  render() {
    const {
      id,
      isRefreshingResearcher,
      onRefreshResearcherPress,
      ...otherProps
    } = this.props;

    const {
      isEditResearcherModalOpen,
      isDeleteResearcherModalOpen
    } = this.state;

    return (
      <VirtualTableRowCell
        {...otherProps}
      >
        <SpinnerIconButton
          name={icons.REFRESH}
          title={translate('RefreshAuthor')}
          isSpinning={isRefreshingResearcher}
          onPress={onRefreshResearcherPress}
        />

        <IconButton
          name={icons.EDIT}
          title={translate('EditAuthor')}
          onPress={this.onEditResearcherPress}
        />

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
      </VirtualTableRowCell>
    );
  }
}

ResearcherIndexActionsCell.propTypes = {
  id: PropTypes.number.isRequired,
  isRefreshingResearcher: PropTypes.bool.isRequired,
  onRefreshResearcherPress: PropTypes.func.isRequired
};

export default ResearcherIndexActionsCell;
