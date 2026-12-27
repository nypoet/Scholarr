import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Form from 'Components/Form/Form';
import FormGroup from 'Components/Form/FormGroup';
import FormInputGroup from 'Components/Form/FormInputGroup';
import FormLabel from 'Components/Form/FormLabel';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { inputTypes } from 'Helpers/Props';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import { chooseVersion, versionChoice, versionOptions } from './versionChoice';

class EditWorkModalContent extends Component {

  //
  // Listeners

  onSavePress = () => {
    const {
      onSavePress
    } = this.props;

    onSavePress(false);

  };

  onVersionChange = ({ value }) => {
    const {
      item,
      onInputChange
    } = this.props;

    const { anyVersionOk, versions } = chooseVersion(value, item.versions.value);

    onInputChange({ name: 'anyVersionOk', value: anyVersionOk });
    onInputChange({ name: 'versions', value: versions });
  };

  //
  // Render

  render() {
    const {
      title,
      researcherName,
      homes,
      item,
      isFetching,
      isPopulated,
      error,
      isSaving,
      onInputChange,
      onModalClose,
      ...otherProps
    } = this.props;

    const {
      monitored,
      anyVersionOk,
      researcherId,
      versions
    } = item;

    const errorMessage = getErrorMessage(error, translate('UnableToLoadVersions'));

    return (
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          Edit - {researcherName} - {title}
        </ModalHeader>

        <ModalBody>
          <Form
            {...otherProps}
          >
            <FormGroup>
              <FormLabel>
                {translate('Monitored')}
              </FormLabel>

              <FormInputGroup
                type={inputTypes.CHECK}
                name="monitored"
                helpText={translate('MonitoredHelpText')}
                {...monitored}
                onChange={onInputChange}
              />
            </FormGroup>

            {
              homes.length > 1 &&
                <FormGroup>
                  <FormLabel>
                    {translate('FiledUnder')}
                  </FormLabel>

                  <FormInputGroup
                    type={inputTypes.SELECT}
                    name="researcherId"
                    helpText={translate('FiledUnderHelpText')}
                    values={homes}
                    {...researcherId}
                    onChange={onInputChange}
                  />
                </FormGroup>
            }

            {
              isFetching &&
                <LoadingIndicator />
            }

            {
              error &&
                <div>{errorMessage}</div>
            }

            {
              isPopulated && !isFetching && !!versions.value.length &&
                <FormGroup>
                  <FormLabel>
                    {translate('Version')}
                  </FormLabel>

                  <FormInputGroup
                    type={inputTypes.SELECT}
                    name="version"
                    helpText={translate('VersionChoiceHelpText')}
                    values={versionOptions(versions.value, translate)}
                    value={versionChoice(anyVersionOk.value, versions.value)}
                    onChange={this.onVersionChange}
                  />
                </FormGroup>
            }

          </Form>
        </ModalBody>
        <ModalFooter>
          <Button
            onPress={onModalClose}
          >
            Cancel
          </Button>

          <SpinnerButton
            isSpinning={isSaving}
            onPress={this.onSavePress}
          >
            Save
          </SpinnerButton>
        </ModalFooter>

      </ModalContent>
    );
  }
}

EditWorkModalContent.propTypes = {
  workId: PropTypes.number.isRequired,
  title: PropTypes.string.isRequired,
  researcherName: PropTypes.string.isRequired,
  homes: PropTypes.arrayOf(PropTypes.object).isRequired,
  item: PropTypes.object.isRequired,
  isFetching: PropTypes.bool.isRequired,
  error: PropTypes.object,
  isPopulated: PropTypes.bool.isRequired,
  isSaving: PropTypes.bool.isRequired,
  onInputChange: PropTypes.func.isRequired,
  onSavePress: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default EditWorkModalContent;
