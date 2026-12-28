import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useDispatch } from 'react-redux';
import * as commandNames from 'Commands/commandNames';
import Alert from 'Components/Alert';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import SelectInput from 'Components/Form/SelectInput';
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
import loadPreviews from './loadPreviews';
import PdfDetailsRow from './PdfDetailsRow';

const modes = [
  {
    key: 'replace',
    get value() {
      return translate('ReplaceThem');
    }
  },
  {
    key: 'fillGaps',
    get value() {
      return translate('FillGapsOnly');
    }
  }
];

function PdfDetailsModalContent({ workIds, onModalClose }) {
  const dispatch = useDispatch();
  const requestedIds = useRef(workIds).current;
  const [mode, setMode] = useState(null);
  const [items, setItems] = useState([]);
  const [checked, setChecked] = useState(0);
  const [unticked, setUnticked] = useState([]);
  const [hasError, setHasError] = useState(false);

  // Starts as Settings > Media Management says
  useEffect(() => {
    const { request, abortRequest } = createAjaxRequest({ url: '/config/mediamanagement', dataType: 'json' });

    request.then(
      ({ existingPdfDetails }) => setMode(existingPdfDetails),
      (xhr) => !xhr.aborted && setHasError(true)
    );

    return abortRequest;
  }, []);

  useEffect(() => {
    if (!mode) {
      return undefined;
    }

    setItems([]);
    setChecked(0);
    setHasError(false);

    const { promise, stop } = loadPreviews(requestedIds, mode === 'fillGaps', (part, count) => {
      setItems((old) => old.concat(part));
      setChecked(count);
    });

    promise.catch(() => setHasError(true));

    return stop;
  }, [mode, requestedIds]);

  const onModeChange = useCallback(({ value }) => setMode(value), []);

  const isDone = checked === requestedIds.length;
  const writable = items.filter((item) => !item.skipped);
  const selected = writable.filter((item) => !unticked.includes(item.workFileId));

  const onWritePress = () => {
    dispatch(executeCommand({
      name: commandNames.WRITE_PDF_DETAILS,
      files: selected.map((item) => item.workFileId),
      fillGapsOnly: mode === 'fillGaps'
    }));

    onModalClose();
  };

  const onTickAllPress = () => {
    setUnticked(selected.length ? writable.map((item) => item.workFileId) : []);
  };

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('WritePdfDetails')}
      </ModalHeader>

      <ModalBody>
        <FormInputHelpText text={translate('WritePdfDetailsHelpText')} />

        {
          !!mode &&
            <label>
              {translate('ExistingPdfDetails')}

              <SelectInput
                name="existingPdfDetails"
                value={mode}
                values={modes}
                onChange={onModeChange}
              />
            </label>
        }

        {
          items.map((item) => {
            return (
              <PdfDetailsRow
                key={item.workFileId}
                {...item}
                isSelected={!unticked.includes(item.workFileId)}
                onSelectedChange={({ value }) => {
                  setUnticked((old) => (value ? old.filter((id) => id !== item.workFileId) : old.concat(item.workFileId)));
                }}
              />
            );
          })
        }

        {
          !isDone && !hasError &&
            <div>
              <LoadingIndicator />
              {translate('PdfDetailsChecked', { checked, total: requestedIds.length })}
            </div>
        }

        {
          isDone && !items.length &&
            <Alert kind={kinds.INFO}>
              {translate('PdfDetailsNothingToWrite')}
            </Alert>
        }

        {
          hasError &&
            <Alert kind={kinds.DANGER}>
              {translate('PdfDetailsPreviewFailed')}
            </Alert>
        }
      </ModalBody>

      <ModalFooter>
        {
          writable.length > 1 &&
            <Button onPress={onTickAllPress}>
              {selected.length ? translate('SelectNone') : translate('SelectAll')}
            </Button>
        }

        <Button onPress={onModalClose}>
          {translate('Cancel')}
        </Button>

        <Button
          kind={kinds.PRIMARY}
          isDisabled={!isDone || !selected.length}
          onPress={onWritePress}
        >
          {translate('WriteIntoPdfs', { count: selected.length })}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

PdfDetailsModalContent.propTypes = {
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default PdfDetailsModalContent;
