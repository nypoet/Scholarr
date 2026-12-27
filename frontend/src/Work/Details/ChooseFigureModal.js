import classNames from 'classnames';
import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useState } from 'react';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import Modal from 'Components/Modal/Modal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import translate from 'Utilities/String/translate';
import styles from './ChooseFigureModal.css';

// Picks the figure on a paper's card from the ones in its PDF, or none (#125)
function ChooseFigureModalContent({ workId, onModalClose }) {
  const [data, setData] = useState(null);
  const [error, setError] = useState(null);
  const [saving, setSaving] = useState(null);

  useEffect(() => {
    const { request, abortRequest } = createAjaxRequest({ url: `/work/${workId}/figures` });

    request.done(setData);
    request.fail((xhr) => {
      if (!xhr.aborted) {
        setError('ChooseFigureUnable');
      }
    });

    return abortRequest;
  }, [workId]);

  const onChoose = useCallback((figure) => {
    setSaving(figure);
    setError(null);

    const { request } = createAjaxRequest({
      url: `/work/${workId}/figure`,
      method: 'PUT',
      contentType: 'application/json',
      dataType: 'text',
      // The first one is the automatic choice
      data: JSON.stringify({ figure: figure === 1 ? null : figure })
    });

    // The page gets the new figure by itself
    request.done(() => onModalClose());
    request.fail(() => {
      setSaving(null);
      setError('ChooseFigureFailed');
    });
  }, [workId, onModalClose]);

  const figures = data?.figures ?? [];
  const selected = saving ?? data?.selected;

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('ChooseFigure')}
      </ModalHeader>

      <ModalBody>
        {!data && !error && <LoadingIndicator />}

        {!!error && <Alert kind={kinds.DANGER}>{translate(error)}</Alert>}

        {!!data && !figures.length && <div>{translate('ChooseFigureNoneFound')}</div>}

        {
          !!figures.length &&
            <>
              <div className={styles.help}>{translate('ChooseFigureHelpText')}</div>

              <div className={styles.figures}>
                {
                  ['', ...figures].map((image, number) => (
                    <Link
                      key={number}
                      className={classNames(styles.figure, number === selected && styles.selected)}
                      aria-pressed={number === selected}
                      isDisabled={saving !== null}
                      onPress={() => onChoose(number)}
                    >
                      {
                        image ?
                          <img
                            className={styles.image}
                            src={image}
                            alt={`${number}`}
                          /> :
                          translate('NoFigure')
                      }
                    </Link>
                  ))
                }
              </div>
            </>
        }
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>
          {translate('Cancel')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

ChooseFigureModalContent.propTypes = {
  workId: PropTypes.number.isRequired,
  onModalClose: PropTypes.func.isRequired
};

function ChooseFigureModal({ isOpen, onModalClose, ...otherProps }) {
  return (
    <Modal
      isOpen={isOpen}
      onModalClose={onModalClose}
    >
      <ChooseFigureModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

ChooseFigureModal.propTypes = {
  isOpen: PropTypes.bool.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default ChooseFigureModal;
