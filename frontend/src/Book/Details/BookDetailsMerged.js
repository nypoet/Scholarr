import PropTypes from 'prop-types';
import React, { useCallback, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import * as commandNames from 'Commands/commandNames';
import SpinnerButton from 'Components/Link/SpinnerButton';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import { kinds, sizes } from 'Helpers/Props';
import { executeCommand } from 'Store/Actions/commandActions';
import createCommandExecutingSelector from 'Store/Selectors/createCommandExecutingSelector';
import translate from 'Utilities/String/translate';
import { mergedNote } from './mergedPreprints';
import styles from './BookDetailsMerged.css';

const isSplittingSelector = createCommandExecutingSelector(commandNames.SPLIT_WORK);

// Says which preprints were merged into this work, and undoes a wrong merge (#101)
function BookDetailsMerged({ bookId, title, preprints }) {
  const dispatch = useDispatch();
  const isSplitting = useSelector(isSplittingSelector);
  const [asked, setAsked] = useState(null);

  const onCancel = useCallback(() => setAsked(null), []);
  const onConfirm = useCallback(() => {
    dispatch(executeCommand({
      name: commandNames.SPLIT_WORK,
      bookId,
      foreignBookId: asked.foreignBookId
    }));
    setAsked(null);
  }, [dispatch, bookId, asked]);

  return (
    <div>
      {
        preprints.map((preprint) => (
          <div
            key={preprint.foreignBookId}
            className={styles.merged}
          >
            <span>{mergedNote(preprint, title)}</span>

            <SpinnerButton
              className={styles.button}
              size={sizes.SMALL}
              isSpinning={isSplitting}
              onPress={() => setAsked(preprint)}
            >
              {translate('Split')}
            </SpinnerButton>
          </div>
        ))
      }

      <ConfirmModal
        isOpen={!!asked}
        kind={kinds.WARNING}
        title={translate('SplitWork')}
        message={translate('SplitWorkMessage', { title: asked?.title ?? '' })}
        confirmLabel={translate('Split')}
        onConfirm={onConfirm}
        onCancel={onCancel}
      />
    </div>
  );
}

BookDetailsMerged.propTypes = {
  bookId: PropTypes.number.isRequired,
  title: PropTypes.string.isRequired,
  preprints: PropTypes.arrayOf(PropTypes.object).isRequired
};

export default BookDetailsMerged;
