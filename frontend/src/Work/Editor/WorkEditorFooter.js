import PropTypes from 'prop-types';
import React, { Component } from 'react';
import * as commandNames from 'Commands/commandNames';
import SelectInput from 'Components/Form/SelectInput';
import SpinnerButton from 'Components/Link/SpinnerButton';
import PageContentFooter from 'Components/Page/PageContentFooter';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import DeleteWorkModal from './Delete/DeleteWorkModal';
import { movePlan } from './moveWorks';
import MoveWorksModal from './MoveWorksModal';
import WorkEditorFooterLabel from './WorkEditorFooterLabel';
import styles from './WorkEditorFooter.css';

const NO_CHANGE = 'noChange';

class WorkEditorFooter extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      monitored: NO_CHANGE,
      rootFolderPath: NO_CHANGE,
      savingTags: false,
      moveToId: null,
      isDeleteWorkModalOpen: false,
      isTagsModalOpen: false,
      isConfirmMoveModalOpen: false,
      destinationRootFolder: null
    };
  }

  componentDidUpdate(prevProps) {
    const {
      isSaving,
      saveError
    } = this.props;

    if (prevProps.isSaving && !isSaving && !saveError) {
      this.setState({
        monitored: NO_CHANGE,
        rootFolderPath: NO_CHANGE,
        savingTags: false
      });
    }
  }

  //
  // Listeners

  onInputChange = ({ name, value }) => {
    this.setState({ [name]: value });

    if (value === NO_CHANGE) {
      return;
    }

    switch (name) {
      case 'monitored':
        this.props.onSaveSelected({ [name]: value === 'monitored' });
        break;
      default:
        this.props.onSaveSelected({ [name]: value });
    }
  };

  onHomeChange = ({ value }) => {
    this.setState({ moveToId: value === NO_CHANGE ? null : Number(value) });
  };

  onMoveWorksPress = () => {
    const { works, researchers, executeCommand } = this.props;
    const { moveToId } = this.state;
    const researcher = researchers.find(({ id }) => id === moveToId);

    executeCommand({
      name: commandNames.MOVE_WORKS,
      workIds: movePlan(works, researcher).moving,
      researcherId: moveToId
    });

    this.onMoveWorksModalClose();
  };

  onMoveWorksModalClose = () => {
    this.setState({ moveToId: null });
  };

  onDeleteSelectedPress = () => {
    this.setState({ isDeleteWorkModalOpen: true });
  };

  onDeleteWorkModalClose = () => {
    this.setState({ isDeleteWorkModalOpen: false });
  };

  //
  // Render

  render() {
    const {
      workIds,
      selectedCount,
      works,
      researchers,
      homes,
      isMoving,
      isSaving,
      isDeleting
    } = this.props;

    const {
      monitored,
      moveToId,
      isDeleteWorkModalOpen
    } = this.state;

    const moveTo = researchers.find(({ id }) => id === moveToId);

    const monitoredOptions = [
      { key: NO_CHANGE, value: translate('NoChange'), isDisabled: true },
      { key: 'monitored', value: translate('Monitored') },
      { key: 'unmonitored', value: translate('Unmonitored') }
    ];

    return (
      <PageContentFooter>
        <div className={styles.inputContainer}>
          <WorkEditorFooterLabel
            label={translate('MonitorBook')}
            isSaving={isSaving && monitored !== NO_CHANGE}
          />

          <SelectInput
            name="monitored"
            value={monitored}
            values={monitoredOptions}
            isDisabled={!selectedCount}
            onChange={this.onInputChange}
          />
        </div>

        <div className={styles.inputContainer}>
          <WorkEditorFooterLabel
            label={translate('FiledUnder')}
            isSaving={isMoving}
          />

          <SelectInput
            name="researcherId"
            value={moveToId ? String(moveToId) : NO_CHANGE}
            values={[
              { key: NO_CHANGE, value: translate('NoChange'), isDisabled: true },
              ...homes
            ]}
            isDisabled={!homes.length || isMoving}
            onChange={this.onHomeChange}
          />
        </div>

        <div className={styles.buttonContainer}>
          <div className={styles.buttonContainerContent}>
            <WorkEditorFooterLabel
              label={translate('SelectedCountBooksSelectedInterp', [selectedCount])}
              isSaving={false}
            />

            <div className={styles.buttons}>
              <SpinnerButton
                className={styles.deleteSelectedButton}
                kind={kinds.DANGER}
                isSpinning={isDeleting}
                isDisabled={!selectedCount || isDeleting}
                onPress={this.onDeleteSelectedPress}
              >
                Delete
              </SpinnerButton>
            </div>
          </div>
        </div>

        <DeleteWorkModal
          isOpen={isDeleteWorkModalOpen}
          workIds={workIds}
          onModalClose={this.onDeleteWorkModalClose}
        />

        {
          !!moveTo &&
            <MoveWorksModal
              {...movePlan(works, moveTo)}
              isOpen={true}
              name={moveTo.researcherName}
              onMovePress={this.onMoveWorksPress}
              onModalClose={this.onMoveWorksModalClose}
            />
        }

      </PageContentFooter>
    );
  }
}

WorkEditorFooter.propTypes = {
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  selectedCount: PropTypes.number.isRequired,
  works: PropTypes.arrayOf(PropTypes.object).isRequired,
  researchers: PropTypes.arrayOf(PropTypes.object).isRequired,
  homes: PropTypes.arrayOf(PropTypes.object).isRequired,
  isMoving: PropTypes.bool.isRequired,
  executeCommand: PropTypes.func.isRequired,
  isSaving: PropTypes.bool.isRequired,
  saveError: PropTypes.object,
  isDeleting: PropTypes.bool.isRequired,
  deleteError: PropTypes.object,
  onSaveSelected: PropTypes.func.isRequired
};

export default WorkEditorFooter;
