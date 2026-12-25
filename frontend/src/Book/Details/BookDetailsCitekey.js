import Clipboard from 'clipboard';
import PropTypes from 'prop-types';
import React, { useEffect, useRef, useState } from 'react';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import { icons, sizes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './BookDetailsCitekey.css';

// The work's citation key; a click copies it (#89). Clipboard.js also works over plain http,
// where browsers turn off their own clipboard API.
function BookDetailsCitekey({ citekey }) {
  const buttonRef = useRef(null);
  const [isCopied, setIsCopied] = useState(false);

  useEffect(() => {
    let timeout = null;
    const clipboard = new Clipboard(buttonRef.current, { text: () => citekey });

    clipboard.on('success', () => {
      clearTimeout(timeout);
      setIsCopied(true);
      timeout = setTimeout(() => setIsCopied(false), 2000);
    });

    return () => {
      clearTimeout(timeout);
      clipboard.destroy();
    };
  }, [citekey]);

  return (
    <button
      ref={buttonRef}
      className={styles.button}
      type="button"
      title={translate('CopyCitekey')}
    >
      <Label
        className={styles.label}
        size={sizes.LARGE}
      >
        <Icon
          name={isCopied ? icons.CHECK : icons.CLIPBOARD}
          size={17}
        />

        <span className={styles.citekey}>
          {citekey}
        </span>
      </Label>
    </button>
  );
}

BookDetailsCitekey.propTypes = {
  citekey: PropTypes.string.isRequired
};

export default BookDetailsCitekey;
