import PropTypes from 'prop-types';
import React, { useCallback, useState } from 'react';
import Alert from 'Components/Alert';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import Modal from 'Components/Modal/Modal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import exportWorks, { BIBTEX, CSL_JSON } from './exportWorks';

function ExportWorksModal({ isOpen, workIds, onModalClose }) {
  const [exporting, setExporting] = useState(null);
  const [failed, setFailed] = useState(false);

  const onClose = useCallback(() => {
    setFailed(false);
    onModalClose();
  }, [onModalClose]);

  const onExport = (format) => {
    setExporting(format);
    setFailed(false);

    exportWorks(workIds, format).then(
      () => {
        setExporting(null);
        onModalClose();
      },
      () => {
        setExporting(null);
        setFailed(true);
      }
    );
  };

  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onClose}
    >
      <ModalContent onModalClose={onClose}>
        <ModalHeader>
          {workIds.length === 1 ? translate('ExportOneWork') : translate('ExportWorks', [workIds.length])}
        </ModalHeader>

        <ModalBody>
          <FormInputHelpText text={translate('ExportCslJsonHelpText')} />
          <FormInputHelpText text={translate('ExportBibtexHelpText')} />

          {
            failed &&
              <Alert kind={kinds.DANGER}>
                {translate('ExportFailed')}
              </Alert>
          }
        </ModalBody>

        <ModalFooter>
          <Button onPress={onClose}>
            {translate('Cancel')}
          </Button>

          {
            [CSL_JSON, BIBTEX].map((format) => {
              return (
                <SpinnerButton
                  key={format}
                  kind={kinds.PRIMARY}
                  isSpinning={exporting === format}
                  isDisabled={!!exporting}
                  onPress={() => onExport(format)}
                >
                  {format}
                </SpinnerButton>
              );
            })
          }
        </ModalFooter>
      </ModalContent>
    </Modal>
  );
}

ExportWorksModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  workIds: PropTypes.arrayOf(PropTypes.number).isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default ExportWorksModal;
