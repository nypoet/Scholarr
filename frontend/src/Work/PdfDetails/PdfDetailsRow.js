import PropTypes from 'prop-types';
import React from 'react';
import CheckInput from 'Components/Form/CheckInput';
import Icon from 'Components/Icon';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './PdfDetailsRow.css';

const labels = {
  title: 'Title',
  writtenBy: 'WorkAuthors',
  publishedIn: 'PdfSubject',
  doi: 'DOI'
};

function PdfDetailsRow({ workFileId, path, changes, skipped, isRemoval, isSelected, onSelectedChange }) {
  return (
    <div className={styles.row}>
      <div className={styles.selected}>
        {
          !skipped &&
            <CheckInput
              name={workFileId.toString()}
              value={isSelected}
              onChange={onSelectedChange}
            />
        }
      </div>

      <div className={styles.details}>
        <div className={styles.file}>
          {path.split(/[\\/]/).pop()}
        </div>

        {
          !!skipped &&
            <div>{translate('PdfLeftAlone', { reason: skipped })}</div>
        }

        {
          !skipped && !changes.length &&
            <div>{translate(isRemoval ? 'PdfOtherDetailsRemoved' : 'PdfOtherDetails')}</div>
        }

        {
          changes.map(({ field, oldValue, newValue }) => {
            return (
              <div key={field} className={styles.change}>
                <div className={styles.field}>{translate(labels[field])}</div>

                <div>
                  {
                    !!oldValue &&
                      <div>
                        <Icon name={icons.SUBTRACT} kind={kinds.DANGER} /> {oldValue}
                      </div>
                  }

                  {
                    !!newValue &&
                      <div>
                        <Icon name={icons.ADD} kind={kinds.SUCCESS} /> {newValue}
                      </div>
                  }
                </div>
              </div>
            );
          })
        }
      </div>
    </div>
  );
}

PdfDetailsRow.propTypes = {
  workFileId: PropTypes.number.isRequired,
  path: PropTypes.string.isRequired,
  changes: PropTypes.arrayOf(PropTypes.object).isRequired,
  skipped: PropTypes.string,
  isRemoval: PropTypes.bool.isRequired,
  isSelected: PropTypes.bool.isRequired,
  onSelectedChange: PropTypes.func.isRequired
};

export default PdfDetailsRow;
