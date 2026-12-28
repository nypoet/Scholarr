import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import * as commandNames from 'Commands/commandNames';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import { executeCommand } from 'Store/Actions/commandActions';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import translate from 'Utilities/String/translate';
import countLeftFiles from './countLeftFiles';
import MissingResearcherRow from './MissingResearcherRow';
import styles from './MissingResearchersModalContent.css';

function translateCount(key, count) {
  return translate(count === 1 ? `${key}One` : `${key}Many`, { count });
}

// Looks up who the unmapped files are by, and adds only the researchers the user leaves ticked (#144)
class MissingResearchersModalContent extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      found: null,
      hasFailed: false,
      selectedIds: []
    };
  }

  componentDidMount() {
    this._isMounted = true;

    this.props.executeCommand({
      name: commandNames.FIND_MISSING_RESEARCHERS,
      commandFinished: this.onSearchFinished
    });
  }

  componentWillUnmount() {
    this._isMounted = false;
  }

  //
  // Listeners

  onSearchFinished = ({ status }) => {
    if (!this._isMounted) {
      return;
    }

    if (status !== 'completed') {
      this.onSearchFailed();
      return;
    }

    createAjaxRequest({ url: '/missingresearcher', dataType: 'json' }).request
      .then(this.onFound, this.onSearchFailed);
  };

  onFound = (found) => {
    if (this._isMounted) {
      this.setState({ found, selectedIds: found.items.map((item) => item.foreignResearcherId) });
    }
  };

  onSearchFailed = () => {
    if (this._isMounted) {
      this.setState({ hasFailed: true });
    }
  };

  onSelectedChange = ({ name, value }) => {
    this.setState(({ selectedIds }) => {
      const others = selectedIds.filter((id) => id !== name);

      return { selectedIds: value ? [...others, name] : others };
    });
  };

  onAddPress = () => {
    this.props.executeCommand({
      name: commandNames.RESCAN_FOLDERS,
      addNewResearchers: true,
      addOnly: this.state.selectedIds,
      filter: 'matched'
    });

    this.props.onModalClose();
  };

  //
  // Render

  render() {
    const { onModalClose } = this.props;
    const { found, hasFailed, selectedIds } = this.state;
    const leftFiles = found ? countLeftFiles(found, selectedIds) : 0;

    return (
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {translate('AddMissingResearchers')}
        </ModalHeader>

        <ModalBody>
          {
            !found && !hasFailed &&
              <div className={styles.searching}>
                <LoadingIndicator />
                {translate('MissingResearchersSearching')}
              </div>
          }

          {
            hasFailed &&
              <Alert kind={kinds.DANGER}>
                {translate('MissingResearchersFailed')}
              </Alert>
          }

          {
            !!found && !found.items.length &&
              <Alert kind={kinds.INFO}>
                {translate('MissingResearchersNone')}
              </Alert>
          }

          {
            !!found && found.items.map((item) => {
              return (
                <MissingResearcherRow
                  key={item.foreignResearcherId}
                  {...item}
                  paperCount={translateCount('MissingResearchersPapers', item.titles.length)}
                  isSelected={selectedIds.includes(item.foreignResearcherId)}
                  onSelectedChange={this.onSelectedChange}
                />
              );
            })
          }

          {
            !!found && found.knownFiles > 0 &&
              <div className={styles.note}>
                {translateCount('MissingResearchersKnownFiles', found.knownFiles)}
              </div>
          }

          {
            leftFiles > 0 &&
              <div className={styles.note}>
                {translateCount('MissingResearchersLeftFiles', leftFiles)}
              </div>
          }
        </ModalBody>

        <ModalFooter>
          <Button onPress={onModalClose}>
            {translate('Cancel')}
          </Button>

          <Button
            kind={kinds.PRIMARY}
            isDisabled={!found || (!selectedIds.length && !found.knownFiles)}
            onPress={this.onAddPress}
          >
            {translate('Add')}
          </Button>
        </ModalFooter>
      </ModalContent>
    );
  }
}

MissingResearchersModalContent.propTypes = {
  executeCommand: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default connect(null, { executeCommand })(MissingResearchersModalContent);
