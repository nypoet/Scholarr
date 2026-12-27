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
import styles from './WorkDetailsMerged.css';

const isSplittingSelector = createCommandExecutingSelector(commandNames.SPLIT_WORK);

// Says which preprints were merged into this work, and undoes a wrong merge (#101)
function WorkDetailsMerged({ workId, title, preprints }) {
  const dispatch = useDispatch();
  const isSplitting = useSelector(isSplittingSelector);
  const [asked, setAsked] = useState(null);

  const onCancel = useCallback(() => setAsked(null), []);
  const onConfirm = useCallback(() => {
    dispatch(executeCommand({
      name: commandNames.SPLIT_WORK,
      workId,
      foreignWorkId: asked.foreignWorkId
    }));
    setAsked(null);
  }, [dispatch, workId, asked]);

  return (
    <div>
      {
        preprints.map((preprint) => (
          <div
            key={preprint.foreignWorkId}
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

WorkDetailsMerged.propTypes = {
  workId: PropTypes.number.isRequired,
  title: PropTypes.string.isRequired,
  preprints: PropTypes.arrayOf(PropTypes.object).isRequired
};

export default WorkDetailsMerged;
