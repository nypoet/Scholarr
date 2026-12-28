import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useRef, useState } from 'react';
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
import createAjaxRequest from 'Utilities/createAjaxRequest';
import translate from 'Utilities/String/translate';
import { citationStyles, getSavedStyle, loadStyle, saveStyle } from './citationStyles';
import copyFormatted from './copyFormatted';
import formatCitations from './formatCitations';
import styles from './CiteWorksModal.css';

function CiteWorksModalContent({ workIds, onModalClose }) {
  const [style, setStyle] = useState(getSavedStyle);
  const [items, setItems] = useState(null);
  const [citations, setCitations] = useState(null);
  const [error, setError] = useState(null);
  const [copyLabel, setCopyLabel] = useState('Copy');
  const element = useRef(null);
  const requestedIds = useRef(workIds);

  useEffect(() => {
    const { request, abortRequest } = createAjaxRequest({
      url: '/work/export',
      method: 'POST',
      contentType: 'application/json',
      dataType: 'json',
      data: JSON.stringify({ workIds: requestedIds.current })
    });

    request.then(setItems, (xhr) => !xhr.aborted && setError('CitationsFailed'));

    return abortRequest;
  }, []);

  useEffect(() => {
    let isCurrent = true;

    setCitations(null);
    setCopyLabel('Copy');

    if (items) {
      loadStyle(style)
        .then(({ CSL, locale, style: file }) => {
          if (isCurrent) {
            setCitations(formatCitations(CSL, items, file, locale));
            setError(null);
          }
        })
        .catch((e) => {
          console.error(e);

          if (isCurrent) {
            setError('CitationsFailed');
          }
        });
    }

    return () => {
      isCurrent = false;
    };
  }, [items, style]);

  const onStyleChange = useCallback(({ value }) => {
    saveStyle(value);
    setStyle(value);
  }, []);

  const onCopyPress = () => {
    const isCopied = copyFormatted(element.current, citations);

    setCopyLabel(isCopied ? 'Copied' : 'Copy');
    setError(isCopied ? null : 'CopyFailed');
  };

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {workIds.length === 1 ? translate('CiteOneWork') : translate('CiteWorks', [workIds.length])}
      </ModalHeader>

      <ModalBody>
        <SelectInput
          name="citationStyle"
          value={style}
          values={citationStyles}
          onChange={onStyleChange}
        />

        {
          !citations && !error &&
            <LoadingIndicator />
        }

        {
          !!citations &&
            <div
              ref={element}
              className={styles.citations}
              // Holds only text and the few tags formatCitations lets through
              dangerouslySetInnerHTML={{ __html: citations.html }}
            />
        }

        {
          !!error &&
            <Alert kind={kinds.DANGER}>
              {translate(error)}
            </Alert>
        }

        <FormInputHelpText text={translate('CitationsHelpText')} />
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>
          {translate('Close')}
        </Button>

        <Button
          kind={kinds.PRIMARY}
          isDisabled={!citations}
          onPress={onCopyPress}
        >
          {translate(copyLabel)}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

CiteWorksModalContent.propTypes = {
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default CiteWorksModalContent;
