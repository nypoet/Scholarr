import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useState } from 'react';
import { useDispatch } from 'react-redux';
import * as commandNames from 'Commands/commandNames';
import Alert from 'Components/Alert';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import SelectInput from 'Components/Form/SelectInput';
import Button from 'Components/Link/Button';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import { executeCommand } from 'Store/Actions/commandActions';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import translate from 'Utilities/String/translate';

// By the implementation of their connection
const targets = {
  Zotero: {
    command: commandNames.SEND_TO_ZOTERO,
    title: () => translate('SendToZotero'),
    helpText: () => translate('SendToZoteroHelpText'),
    notSetUp: () => translate('ZoteroNotSetUp')
  },
  Paperless: {
    command: commandNames.SEND_TO_PAPERLESS,
    title: () => translate('SendToPaperless'),
    helpText: () => translate('SendToPaperlessHelpText'),
    notSetUp: () => translate('PaperlessNotSetUp')
  }
};

function SendWorksModalContent({ target, workIds, onModalClose }) {
  const { command, title, helpText, notSetUp } = targets[target];
  const dispatch = useDispatch();
  const [connections, setConnections] = useState(null);
  const [selectedId, setSelectedId] = useState(null);
  const [hasError, setHasError] = useState(false);

  useEffect(() => {
    const { request, abortRequest } = createAjaxRequest({ url: '/notification', dataType: 'json' });

    request.then((notifications) => {
      const found = notifications
        .filter(({ implementation }) => implementation === target)
        .map(({ id, name }) => ({ key: id, value: name }));

      setConnections(found);
      setSelectedId(found[0]?.key);
    }, (xhr) => !xhr.aborted && setHasError(true));

    return abortRequest;
  }, [target]);

  const onConnectionChange = useCallback(({ value }) => setSelectedId(parseInt(value)), []);

  const onSendPress = () => {
    dispatch(executeCommand({
      name: command,
      workIds,
      notificationId: selectedId
    }));

    onModalClose();
  };

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {title()}
      </ModalHeader>

      <ModalBody>
        {
          !connections && !hasError &&
            <LoadingIndicator />
        }

        {
          hasError &&
            <Alert kind={kinds.DANGER}>
              {translate('ConnectionsFailed')}
            </Alert>
        }

        {
          connections?.length === 0 &&
            <Alert kind={kinds.INFO}>
              {notSetUp()} <Link to="/settings/connect">{translate('AddUnderConnect')}</Link>
            </Alert>
        }

        {
          !!connections?.length &&
            <div>
              {
                connections.length > 1 &&
                  <SelectInput
                    name="connection"
                    value={selectedId}
                    values={connections}
                    onChange={onConnectionChange}
                  />
              }

              <FormInputHelpText text={helpText()} />
            </div>
        }
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>
          {translate('Cancel')}
        </Button>

        <Button
          kind={kinds.PRIMARY}
          isDisabled={!selectedId || !workIds.length}
          onPress={onSendPress}
        >
          {translate('SendWorks', { count: workIds.length })}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

SendWorksModalContent.propTypes = {
  target: PropTypes.oneOf(Object.keys(targets)).isRequired,
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default SendWorksModalContent;
