import PropTypes from 'prop-types';
import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

// Says which version came out, when an entry is not the paper's first appearance
function CalendarEntryLabel({ entry }) {
  if (entry.type === 'arxivVersion') {
    return <Label kind={kinds.INFO}>arXiv v{entry.arxivVersion}</Label>;
  }

  if (entry.type === 'published') {
    return <Label kind={kinds.SUCCESS}>{translate('CalendarPublished')}</Label>;
  }

  return null;
}

CalendarEntryLabel.propTypes = {
  entry: PropTypes.object.isRequired
};

export default CalendarEntryLabel;
